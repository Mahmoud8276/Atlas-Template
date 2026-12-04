using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Validators.Common;
using FluentValidation;

namespace Atlas.Template.Core.Validators.AppUserDtosValidators
{
    public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
    {
        public UpdateUserDtoValidator()
        {
            RuleFor(x => x.PhoneNumber!)
                .PhoneNumberFormat()
                .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
        }
    }
}
