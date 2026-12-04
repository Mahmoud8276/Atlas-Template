using Atlas.Template.Core.Dtos.AccountDtos;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class ResetPasswordDtoValidator : AbstractValidator<ResetPasswordDto>
    {
        public ResetPasswordDtoValidator()
        {
            RuleFor(x => x.Token)
                .NotEmpty().WithMessage("Reset password token is required!");

            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("User ID is required!");

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("New password is required!");

            RuleFor(x => x.NewPasswordConfirmation)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Password Confirmation is required!")
                .Equal(x => x.NewPassword)
                .WithMessage("Password and Password Confirmation do not match!");
        }
    }
}
