using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Validators.Common;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        public RegisterDtoValidator()
        {
            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Email Address Is Required!")
                .EmailAddress().WithMessage("Invalid Email Address!");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("First Name Is Required!");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Last Name Is Required!");

            RuleFor(x => x.PhoneNumber)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Phone Number Is Required!")
                .PhoneNumberFormat();

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password Is Required!");

            RuleFor(x => x.PasswordConfirmation)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Password Confirmation Is Required!")
                .Equal(x => x.Password)
                .WithMessage("Password and Password Confirmation Does not Match!");
        }
    }
}
