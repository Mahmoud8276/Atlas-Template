using Atlas.Template.Core.Validators.AccountDtosValidators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class Validation
    {
        public static IServiceCollection AddValidation(this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<LoginDtoValidator>();

            return services;
        }
    }
}
