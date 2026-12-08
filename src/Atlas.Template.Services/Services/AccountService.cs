using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Constants;
using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Services.Emails;
using Atlas.Template.Services.Helpers;
using Atlas.Template.Services.IServices;
using Atlas.Template.Services.Mappings;
using Atlas.Template.Services.Responses;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Atlas.Template.Services.Services
{

    public class AccountService : IAccountService
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AccountService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IExternalAuthProviderResolver _externalAuthProviderResolver;
        private readonly IFileStorage _userImages;

        public AccountService(
            SignInManager<AppUser> signInManager,
            UserManager<AppUser> userManager,
            ITokenService tokenService,
            IConfiguration configuration,
            IEmailService emailService,
            IUnitOfWork unitOfWork,
            ILogger<AccountService> logger,
            IHttpContextAccessor httpContextAccessor,
            IExternalAuthProviderResolver externalAuthProviderResolver,
            IStorageResolver storageResolver)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _tokenService = tokenService;
            _configuration = configuration;
            _emailService = emailService;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _externalAuthProviderResolver = externalAuthProviderResolver;
            _userImages = storageResolver.Get(StorageVendor.Local, StorageVisibility.Public);
        }

        private async Task<bool> UserExistsAsync(string email)
        {
            return await _userManager.FindByEmailAsync(email) is not null;
        }

        private async Task<string> GenerateConfirmEmailUrlAsync(AppUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var baseUrl = _configuration["Storage:BaseUrl"];
            var confirmEmailUrl = $"{baseUrl}/api/v1/account/confirm-email?userId={user.Id}&token={encodedToken}";
            return confirmEmailUrl;
        }

        private async Task<string> GenerateForgetPasswordUrlAsync(AppUser appUser, string clientUrl)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(appUser);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var forgetPasswordUrl = $"{clientUrl}?userId={appUser.Id}&token={encodedToken}";
            return forgetPasswordUrl;
        }
        private async Task RemoveUserImageAsync(string? imageName)
        {
            if (!string.IsNullOrEmpty(imageName))
            {
                await _userImages.DeleteAsync(imageName, StorageFolders.UserImages);
            }
        }

        private async Task<string> UploadUserImageAsync(IFormFile image)
        {
            await using var stream = image.OpenReadStream();

            var stored = await _userImages.UploadAsync(
                stream,
                image.FileName,
                image.ContentType,
                StorageFolders.UserImages,
                image.Length);

            return stored.FileName;
        }

        private async Task<LoginDetailsDto> BuildLoginResultAsync(AppUser user)
        {
            RefreshToken refreshToken;
            if (user.RefreshTokens.Any(token => token.IsActive))
            {
                refreshToken = user.RefreshTokens.First(token => token.IsActive);
            }
            else
            {
                refreshToken = _tokenService.GenerateRefreshToken();
                user.RefreshTokens.Add(refreshToken);
                await _userManager.UpdateAsync(user);
            }

            var userDetails = await user.ToDetailsDtoAsync(_userImages, _userManager);

            return new LoginDetailsDto()
            {
                User = userDetails,
                AccessToken = await _tokenService.GenerateAccessTokenAsync(user),
                RefreshToken = refreshToken.Token,
                RefreshTokenExpiration = refreshToken.ExpiresOn
            };
        }

        private async Task<AppUser> GetUserWithRefreshTokensAsync(string userId)
        {
            var user = await _userManager.Users
                                         .Include(u => u.RefreshTokens)
                                         .FirstOrDefaultAsync(u => u.Id == userId);

            if (user is null)
                throw new ConflictException("The user account could not be loaded.");

            return user;
        }

        private async Task<AppUser> FindOrCreateExternalUserAsync(ExternalUserInfo externalUser)
        {
            // 1. The external identity is already linked to a local account.
            var linkedUser = await _userManager.FindByLoginAsync(externalUser.Provider, externalUser.ProviderKey);
            if (linkedUser is not null)
                return await GetUserWithRefreshTokensAsync(linkedUser.Id);

            // 2. A local account already owns the provider-verified email address.
            //    Auto-link only when the provider vouches for the email; otherwise we
            //    could attach an external identity to an account it does not own.
            if (externalUser.EmailVerified && !string.IsNullOrWhiteSpace(externalUser.Email))
            {
                var existingUser = await _userManager.FindByEmailAsync(externalUser.Email);
                if (existingUser is not null)
                {
                    await LinkExternalLoginAsync(existingUser, externalUser);
                    return await GetUserWithRefreshTokensAsync(existingUser.Id);
                }
            }

            // 3. No account matches, create a brand new one.
            return await CreateExternalUserAsync(externalUser);
        }

        private async Task LinkExternalLoginAsync(AppUser user, ExternalUserInfo externalUser)
        {
            var loginInfo = new UserLoginInfo(externalUser.Provider, externalUser.ProviderKey, externalUser.Provider);
            var result = await _userManager.AddLoginAsync(user, loginInfo);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(error => error.Description));
                throw new ConflictException($"Failed to link the {externalUser.Provider} account: {errors}");
            }
        }

        private async Task<AppUser> CreateExternalUserAsync(ExternalUserInfo externalUser)
        {
            var appUser = new AppUser()
            {
                Email = externalUser.Email,
                UserName = await GenerateUniqueUserNameAsync(externalUser),
                FirstName = externalUser.FirstName ?? string.Empty,
                LastName = externalUser.LastName ?? string.Empty,
                // The provider owns and verifies the address, so there is nothing left for us to confirm.
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(appUser);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(error => error.Description));
                throw new ConflictException($"Failed to create a user from the {externalUser.Provider} account: {errors}");
            }

            var roleResult = await _userManager.AddToRoleAsync(appUser, AppUserRoles.User.ToString());
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(appUser);
                var errors = string.Join(", ", roleResult.Errors.Select(error => error.Description));
                throw new ConflictException($"Failed to assign the default role to the external user: {errors}");
            }

            var loginInfo = new UserLoginInfo(externalUser.Provider, externalUser.ProviderKey, externalUser.Provider);
            var loginResult = await _userManager.AddLoginAsync(appUser, loginInfo);
            if (!loginResult.Succeeded)
            {
                await _userManager.DeleteAsync(appUser);
                var errors = string.Join(", ", loginResult.Errors.Select(error => error.Description));
                throw new ConflictException($"Failed to link the {externalUser.Provider} account: {errors}");
            }

            return appUser;
        }

        private async Task<string> GenerateUniqueUserNameAsync(ExternalUserInfo externalUser)
        {
            var baseName = !string.IsNullOrWhiteSpace(externalUser.Email)
                ? externalUser.Email.Split('@')[0]
                : $"{externalUser.Provider}{externalUser.ProviderKey}";

            baseName = new string(baseName.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrEmpty(baseName))
                baseName = externalUser.Provider;

            var userName = baseName;
            var suffix = 0;
            while (await _userManager.FindByNameAsync(userName) is not null)
            {
                suffix++;
                userName = $"{baseName}{suffix}";
            }

            return userName;
        }




        public async Task<Response> RegisterUserAsync(RegisterDto dto)
        {
            if (await UserExistsAsync(dto.Email))
                return Response.Fail("User Already Exists");

            var appUser = new AppUser()
            {
                Email = dto.Email,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                UserName = dto.Email.Split('@')[0],
                PhoneNumber = dto.PhoneNumber
            };

            if (dto.UserImage != null)
            {
                appUser.Image = await UploadUserImageAsync(dto.UserImage);
            }

            using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var result = await _userManager.CreateAsync(appUser, dto.Password);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    await RemoveUserImageAsync(appUser.Image);
                    var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                    return Response.Fail(
                        message: "User registration failed",
                        details: $"{errors}");
                }

                result = await _userManager.AddToRoleAsync(appUser, AppUserRoles.User.ToString());
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    await RemoveUserImageAsync(appUser.Image);
                    var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                    return Response.InternalServerError(
                        message: "Failed to assign role to user",
                        details: $"{errors}");
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                await RemoveUserImageAsync(appUser.Image);
                throw;
            }

            try
            {
                await _emailService.SendAsync(new ConfirmAccountEmail(
                    to: appUser.Email,
                    recipientName: $"{appUser.FirstName} {appUser.LastName}",
                    firstName: appUser.FirstName,
                    emailConfirmationLink: await GenerateConfirmEmailUrlAsync(appUser)));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Registration succeeded but confirmation email failed to send for {Email}", appUser.Email);
                return Response.Success(message: "Registered successfully, but we couldn't send your confirmation email — please use \"resend confirmation\" to try again.");
            }

            return Response.Success(message: "registered successfully, please check your email to confirm your account");
        }

        public async Task<Response<LoginDetailsDto>> LoginUserAsync(LoginDto dto)
        {
            // Identity stores an uppercase normalized email; matching on it keeps login
            // behaviour consistent on case-insensitive (SQL Server) and case-sensitive
            // (PostgreSQL) providers alike.
            var normalizedEmail = _userManager.NormalizeEmail(dto.Email);

            var user = await _userManager.Users
                                        .Include(u => u.RefreshTokens)
                                        .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
            if (user is null)
                return Response<LoginDetailsDto>.Unauthorized("Invalid Email Or Password!");

            if (!user.EmailConfirmed)
                return Response<LoginDetailsDto>.Unauthorized("Email is not confirmed!");


            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
            if (!signInResult.Succeeded)
                return Response<LoginDetailsDto>.Unauthorized("Invalid Email Or Password!");

            return Response<LoginDetailsDto>.Success(await BuildLoginResultAsync(user));
        }

        public async Task<Response<LoginDetailsDto>> ExternalLoginAsync(ExternalLoginDto dto)
        {
            var provider = _externalAuthProviderResolver.Resolve(dto.Provider);

            ExternalUserInfo externalUser;
            try
            {
                externalUser = await provider.ValidateAsync(dto);
            }
            catch (AppException ex)
            {
                _logger.LogWarning(ex, "External token validation failed for provider {Provider}", provider.Name);
                return Response<LoginDetailsDto>.Fail(ex.Message, (int)ex.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "External token validation failed for provider {Provider}", provider.Name);
                return Response<LoginDetailsDto>.Unauthorized("Invalid external authentication token.");
            }

            var user = await FindOrCreateExternalUserAsync(externalUser);

            return Response<LoginDetailsDto>.Success(await BuildLoginResultAsync(user));
        }

        public Response GetExternalLoginProviders()
        {
            var providers = _externalAuthProviderResolver.GetEnabledProviders()
                .Select(provider => provider.Name)
                .ToList();

            return Response.Success(data: providers);
        }

        public async Task<Response> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Response.NotFound("User not found");

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                return Response.Fail(
                    message: "Email confirmation failed",
                    details: $"{errors}");
            }

            return Response.Success(message: "Email confirmed successfully");
        }

        public async Task<Response> SendConfirmEmailAsync(ConfirmEmailDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null || user.EmailConfirmed)
                return Response.Success(message: "Check your inbox, please!");

            try
            {
                await _emailService.SendAsync(new ConfirmAccountEmail(
                    to: user.Email,
                    recipientName: $"{user.FirstName} {user.LastName}",
                    firstName: user.FirstName,
                    emailConfirmationLink: await GenerateConfirmEmailUrlAsync(user)));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to resend confirmation email for {Email}", user.Email);
            }

            return Response.Success(message: "Check your inbox, please!");
        }

        public async Task<Response> ForgetPasswordAsync(ForgetPasswordDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return Response.Success(message: "Check your inbox");

            try
            {
                await _emailService.SendAsync(new ForgetPasswordEmail(
                    to: user.Email,
                    recipientName: user.FirstName,
                    resetLink: await GenerateForgetPasswordUrlAsync(user, dto.ClientUrl)
                ));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send forget password email for {Email}", user.Email);
            }

            return Response.Success(message: "check your inbox");
        }

        public async Task<Response> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null)
                return Response.NotFound("User not found");

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, dto.NewPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                return Response.Fail(
                    message: "Password reset failed",
                    details: $"{errors}");
            }

            return Response.Success(message: "Password has been reset successfully!");
        }

        public async Task<Response<LoginDetailsDto>> RefreshTokenAsync(string refreshToken)
        {
            var user = await _userManager.Users.Include(u => u.RefreshTokens)
                .SingleOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == refreshToken));

            if (user == null)
                return Response<LoginDetailsDto>.Fail("Invalid token");

            var token = user.RefreshTokens.Single(t => t.Token == refreshToken);
            if (!token.IsActive)
                return Response<LoginDetailsDto>.Fail("Invalid token");

            token.RevokedOn = DateTime.UtcNow;

            var newRefreshToken = _tokenService.GenerateRefreshToken();
            user.RefreshTokens.Add(newRefreshToken);
            await _userManager.UpdateAsync(user);

            var userDetails = await user.ToDetailsDtoAsync(_userImages, _userManager);

            return Response<LoginDetailsDto>.Success(new LoginDetailsDto()
            {
                User = userDetails,
                AccessToken = await _tokenService.GenerateAccessTokenAsync(user),
                RefreshToken = newRefreshToken.Token,
                RefreshTokenExpiration = newRefreshToken.ExpiresOn
            });
        }

        public async Task<Response> RevokeRefreshTokenAsync(string refreshToken)
        {
            var user = await _userManager.Users.Include(u => u.RefreshTokens)
                .SingleOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == refreshToken));

            if (user == null)
                return Response.Fail("Invalid token");

            var token = user.RefreshTokens.Single(t => t.Token == refreshToken);
            if (!token.IsActive)
                return Response.Fail("Invalid token");

            token.RevokedOn = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            return Response.Success(message: "Refresh token revoked successfully");
        }

        public async Task<Response> GetUserDataAsync()
        {
            var userId = _httpContextAccessor.HttpContext.GetRequiredUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Response.NotFound(message: "User does not exist!");

            var userDetails = await user.ToDetailsDtoAsync(_userImages, _userManager);

            return Response.Success(data: userDetails);
        }

        public async Task<Response> UpdateUserDataAsync(UpdateUserDto dto)
        {
            var userId = _httpContextAccessor.HttpContext.GetRequiredUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Response.NotFound(message: "User does not exist!");

            var previousImage = user.Image;

            user.FirstName = dto.FirstName ?? user.FirstName;
            user.LastName = dto.LastName ?? user.LastName;
            user.PhoneNumber = dto.PhoneNumber ?? user.PhoneNumber;

            string? newlyUploadedImage = null;
            if (dto.RemoveImage)
            {
                user.Image = null;
            }
            else if (dto.UserImage != null)
            {
                newlyUploadedImage = await UploadUserImageAsync(dto.UserImage);
                user.Image = newlyUploadedImage;
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                if (newlyUploadedImage != null)
                    await RemoveUserImageAsync(newlyUploadedImage);

                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                return Response.Fail(
                    message: "Failed to update profile",
                    details: errors);
            }

            if ((dto.RemoveImage || newlyUploadedImage != null) && !string.IsNullOrEmpty(previousImage))
                await RemoveUserImageAsync(previousImage);

            var userDetails = await user.ToDetailsDtoAsync(_userImages, _userManager);

            return Response.Success(userDetails);
        }

        public async Task<Response> DeleteUserDataAsync()
        {
            var userId = _httpContextAccessor.HttpContext.GetRequiredUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Response.NotFound(message: "User does not exist!");

            var previousImage = user.Image;

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                return Response.Fail(
                    message: "Failed to delete user",
                    details: errors);
            }

            await RemoveUserImageAsync(previousImage);

            return Response.Success(message: "User deleted successfully");
        }

        public async Task<Response> ChangePasswordAsync(ChangePasswordDto dto)
        {
            var userId = _httpContextAccessor.HttpContext.GetRequiredUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Response.NotFound(message: "User does not exist!");

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                return Response.Fail(
                    message: "Failed to change user password",
                    details: errors);
            }

            return Response.Success(message: "User password has been changed successfully");
        }
    }
}
