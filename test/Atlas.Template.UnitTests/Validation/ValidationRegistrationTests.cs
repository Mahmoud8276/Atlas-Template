using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Validators.AccountDtosValidators;
using Atlas.Template.Core.Validators.AppUserDtosValidators;
using Atlas.Template.Services.ApplicatoinServicesConfig;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Atlas.Template.UnitTests.Validation;

public class ValidationRegistrationTests
{
    [Fact]
    public void AddValidation_RegistersEveryRequestValidator()
    {
        var services = new ServiceCollection();
        services.AddValidation();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        Assert.IsType<LoginDtoValidator>(scopedProvider.GetService<IValidator<LoginDto>>());
        Assert.IsType<RegisterDtoValidator>(scopedProvider.GetService<IValidator<RegisterDto>>());
        Assert.IsType<ChangePasswordDtoValidator>(scopedProvider.GetService<IValidator<ChangePasswordDto>>());
        Assert.IsType<ResetPasswordDtoValidator>(scopedProvider.GetService<IValidator<ResetPasswordDto>>());
        Assert.IsType<ConfirmEmailDtoValidator>(scopedProvider.GetService<IValidator<ConfirmEmailDto>>());
        Assert.IsType<ForgetPasswordDtoValidator>(scopedProvider.GetService<IValidator<ForgetPasswordDto>>());
        Assert.IsType<ExternalLoginDtoValidator>(scopedProvider.GetService<IValidator<ExternalLoginDto>>());
        Assert.IsType<UpdateUserDtoValidator>(scopedProvider.GetService<IValidator<UpdateUserDto>>());
    }
}
