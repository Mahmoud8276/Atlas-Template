using Atlas.Template.Core.Dtos.AccountDtos;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class LoginDtoValidator : AbstractValidator<LoginDto>
    {
        public LoginDtoValidator()
        {
            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Email Is Required!")
                .EmailAddress().WithMessage("Invalid Email!");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password Is Required!");
        }
    }
}
