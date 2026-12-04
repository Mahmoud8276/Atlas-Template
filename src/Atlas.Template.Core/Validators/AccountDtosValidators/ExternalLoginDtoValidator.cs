using Atlas.Template.Core.Dtos.AccountDtos;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AccountDtosValidators
{
    public class ExternalLoginDtoValidator : AbstractValidator<ExternalLoginDto>
    {
        public ExternalLoginDtoValidator()
        {
            RuleFor(x => x.Provider)
                .NotEmpty().WithMessage("Provider Is Required!");

            // A provider either issues an id_token (Google, Apple, ...) or an
            // access_token (Facebook, GitHub, ...); at least one is required.
            RuleFor(x => x.IdToken)
                .NotEmpty()
                .When(x => string.IsNullOrWhiteSpace(x.AccessToken))
                .WithMessage("Either an id token or an access token is required.");
        }
    }
}
