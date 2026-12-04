using Atlas.Template.Core.Dtos.AccountDtos;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class ConfirmEmailDtoValidator : AbstractValidator<ConfirmEmailDto>
    {
        public ConfirmEmailDtoValidator()
        {
            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Email is required!")
                .EmailAddress().WithMessage("Invalid Email Address");
        }
    }
}
