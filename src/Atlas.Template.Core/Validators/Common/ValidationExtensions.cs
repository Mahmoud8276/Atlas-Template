using System;
using FluentValidation;

namespace Atlas.Template.Core.Validators.Common
{
    /// <summary>
    /// Reusable validation rules shared by request DTO validators.
    /// </summary>
    public static class ValidationExtensions
    {
        private const string PhoneNumberPattern = @"^\+?[0-9\s\-\(\)]{7,20}$";

        public static IRuleBuilderOptions<T, string> PhoneNumberFormat<T>(
            this IRuleBuilder<T, string> ruleBuilder)
            => ruleBuilder
                .Matches(PhoneNumberPattern)
                .WithMessage("Invalid phone number!");

        public static IRuleBuilderOptions<T, string> AbsoluteUrl<T>(
            this IRuleBuilder<T, string> ruleBuilder)
            => ruleBuilder
                .Must(BeAnAbsoluteHttpUrl)
                .WithMessage("Invalid URL!");

        private static bool BeAnAbsoluteHttpUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return true;

            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
