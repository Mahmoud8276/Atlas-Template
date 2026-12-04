using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Validators.AccountDtosValidators;
using Atlas.Template.Core.Validators.AppUserDtosValidators;
using FluentValidation.TestHelper;

namespace Atlas.Template.UnitTests.Validation;

public class AccountDtoValidatorTests
{
    [Fact]
    public void LoginDtoValidator_AcceptsValidCredentials()
    {
        var dto = new LoginDto
        {
            Email = "user@example.com",
            Password = "secret"
        };

        var result = new LoginDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void LoginDtoValidator_RejectsMissingCredentials()
    {
        var dto = new LoginDto
        {
            Email = string.Empty,
            Password = string.Empty
        };

        var result = new LoginDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Email Is Required!");
        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password Is Required!");
    }

    [Fact]
    public void LoginDtoValidator_RejectsInvalidEmail()
    {
        var dto = new LoginDto
        {
            Email = "not-an-email",
            Password = "secret"
        };

        var result = new LoginDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Invalid Email!");
    }

    [Fact]
    public void RegisterDtoValidator_AcceptsValidRegistration()
    {
        var dto = new RegisterDto
        {
            Email = "user@example.com",
            Password = "Password1!",
            PasswordConfirmation = "Password1!",
            FirstName = "Jane",
            LastName = "Doe",
            PhoneNumber = "+1234567890"
        };

        var result = new RegisterDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RegisterDtoValidator_RejectsMismatchedPasswords()
    {
        var dto = new RegisterDto
        {
            Email = "user@example.com",
            Password = "Password1!",
            PasswordConfirmation = "Different1!",
            FirstName = "Jane",
            LastName = "Doe",
            PhoneNumber = "+1234567890"
        };

        var result = new RegisterDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.PasswordConfirmation)
              .WithErrorMessage("Password and Password Confirmation Does not Match!");
    }

    [Fact]
    public void RegisterDtoValidator_RejectsMissingRequiredFields()
    {
        var dto = new RegisterDto
        {
            Email = string.Empty,
            Password = string.Empty,
            PasswordConfirmation = string.Empty,
            FirstName = string.Empty,
            LastName = string.Empty,
            PhoneNumber = string.Empty
        };

        var result = new RegisterDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
        result.ShouldHaveValidationErrorFor(x => x.PasswordConfirmation);
        result.ShouldHaveValidationErrorFor(x => x.FirstName);
        result.ShouldHaveValidationErrorFor(x => x.LastName);
        result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
    }

    [Fact]
    public void RegisterDtoValidator_RejectsInvalidPhoneNumber()
    {
        var dto = new RegisterDto
        {
            Email = "user@example.com",
            Password = "Password1!",
            PasswordConfirmation = "Password1!",
            FirstName = "Jane",
            LastName = "Doe",
            PhoneNumber = "abc"
        };

        var result = new RegisterDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.PhoneNumber)
              .WithErrorMessage("Invalid phone number!");
    }

    [Fact]
    public void ChangePasswordDtoValidator_RejectsMismatchedPasswords()
    {
        var dto = new ChangePasswordDto
        {
            CurrentPassword = "old-password",
            NewPassword = "new-password",
            NewPasswordConfirmation = "different-password"
        };

        var result = new ChangePasswordDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.NewPasswordConfirmation)
              .WithErrorMessage("Password and Password Confirmation do not match!");
    }

    [Fact]
    public void ChangePasswordDtoValidator_RejectsMissingFields()
    {
        var dto = new ChangePasswordDto();

        var result = new ChangePasswordDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.CurrentPassword);
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
        result.ShouldHaveValidationErrorFor(x => x.NewPasswordConfirmation);
    }

    [Fact]
    public void ResetPasswordDtoValidator_RejectsMismatchedPasswords()
    {
        var dto = new ResetPasswordDto
        {
            Token = "token",
            UserId = "user-id",
            NewPassword = "new-password",
            NewPasswordConfirmation = "different-password"
        };

        var result = new ResetPasswordDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.NewPasswordConfirmation);
    }

    [Fact]
    public void ResetPasswordDtoValidator_RejectsMissingFields()
    {
        var dto = new ResetPasswordDto();

        var result = new ResetPasswordDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Token);
        result.ShouldHaveValidationErrorFor(x => x.UserId);
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
        result.ShouldHaveValidationErrorFor(x => x.NewPasswordConfirmation);
    }

    [Fact]
    public void ConfirmEmailDtoValidator_RejectsInvalidEmail()
    {
        var dto = new ConfirmEmailDto { Email = "not-an-email" };

        var result = new ConfirmEmailDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Invalid Email Address");
    }

    [Fact]
    public void ForgetPasswordDtoValidator_AcceptsValidPayload()
    {
        var dto = new ForgetPasswordDto
        {
            Email = "user@example.com",
            ClientUrl = "https://example.com/reset-password"
        };

        var result = new ForgetPasswordDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ForgetPasswordDtoValidator_RejectsInvalidEmailAndUrl()
    {
        var dto = new ForgetPasswordDto
        {
            Email = "not-an-email",
            ClientUrl = "not-a-url"
        };

        var result = new ForgetPasswordDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Invalid email address!");
        result.ShouldHaveValidationErrorFor(x => x.ClientUrl)
              .WithErrorMessage("Invalid URL!");
    }

    [Fact]
    public void ExternalLoginDtoValidator_AcceptsIdToken()
    {
        var dto = new ExternalLoginDto
        {
            Provider = "Google",
            IdToken = "id-token"
        };

        var result = new ExternalLoginDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ExternalLoginDtoValidator_AcceptsAccessToken()
    {
        var dto = new ExternalLoginDto
        {
            Provider = "Facebook",
            AccessToken = "access-token"
        };

        var result = new ExternalLoginDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ExternalLoginDtoValidator_RejectsMissingProviderAndTokens()
    {
        var dto = new ExternalLoginDto
        {
            Provider = string.Empty
        };

        var result = new ExternalLoginDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Provider)
              .WithErrorMessage("Provider Is Required!");
        result.ShouldHaveValidationErrorFor(x => x.IdToken)
              .WithErrorMessage("Either an id token or an access token is required.");
    }

    [Fact]
    public void UpdateUserDtoValidator_AllowsMissingOptionalFields()
    {
        var dto = new UpdateUserDto();

        var result = new UpdateUserDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateUserDtoValidator_RejectsInvalidPhoneNumber()
    {
        var dto = new UpdateUserDto { PhoneNumber = "abc" };

        var result = new UpdateUserDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.PhoneNumber)
              .WithErrorMessage("Invalid phone number!");
    }

    [Fact]
    public void UpdateUserDtoValidator_AcceptsValidPhoneNumber()
    {
        var dto = new UpdateUserDto { PhoneNumber = "+1234567890" };

        var result = new UpdateUserDtoValidator().Validate(dto);

        Assert.True(result.IsValid);
    }
}
