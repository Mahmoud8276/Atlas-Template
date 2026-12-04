using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Validators.Common;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class ForgetPasswordDtoValidator : AbstractValidator<ForgetPasswordDto>
    {
        public ForgetPasswordDtoValidator()
        {
            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Email is required!")
                .EmailAddress().WithMessage("Invalid email address!");

            RuleFor(x => x.ClientUrl)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Client URL is required!")
                .AbsoluteUrl();
        }
    }
}
