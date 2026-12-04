# 14 — Validation

Atlas uses **FluentValidation** instead of DataAnnotations for request DTOs. Validators live beside the DTOs in Core, are registered once through `AddValidation()`, and a global action filter turns a failed validation into a standard `ValidationProblemDetails` response before the controller runs.

## Why FluentValidation?

DataAnnotations keep simple rules next to the property they apply to, but they get awkward once a rule involves more than one property (password confirmation), depends on a condition (external login accepts an id token *or* an access token), or needs to be reused. FluentValidation puts every rule for a DTO in one class, keeps it unit-testable without HTTP, and lets the same validator be used by both the API filter and the generic `WriteService` pipeline.

## Where validators live

Validators belong to the **Core** layer:

```text
src/Atlas.Template.Core/
└── Validators/
    ├── AccountDtosValidators/
    │   ├── LoginDtoValidator.cs
    │   ├── RegisterDtoValidator.cs
    │   ├── ChangePasswordDtoValidator.cs
    │   ├── ResetPasswordDtoValidator.cs
    │   ├── ConfirmEmailDtoValidator.cs
    │   ├── ForgetPasswordDtoValidator.cs
    │   └── ExternalLoginDtoValidator.cs
    ├── AppUserDtosValidators/
    │   └── UpdateUserDtoValidator.cs
    └── Common/
        └── ValidationExtensions.cs
```

The DTO and its validator sit in the same layer, so validators stay independent of HTTP and can be reused by any service. `ValidationExtensions` holds the shared `PhoneNumberFormat()` and `AbsoluteUrl()` rules so the same pattern is not repeated in several validators.

> Core references the `FluentValidation` package, but still depends on no other project. The package is a library dependency, not a layer dependency.

## Registering validators

`AddValidation()` is called from `AddApplicationServices()` in the Services layer:

```csharp
public static IServiceCollection AddValidation(this IServiceCollection services)
{
    services.AddValidatorsFromAssemblyContaining<LoginDtoValidator>();

    return services;
}
```

`AddValidatorsFromAssemblyContaining<LoginDtoValidator>()` scans the whole Core assembly, so a new validator is picked up automatically — there is no per-validator registration to remember. `LoginDtoValidator` is only used as a marker for "the assembly where validators live".

## The global validation filter

`Program.cs` adds the filter to every controller:

```csharp
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
});
```

`ValidationFilter` (`src/Atlas.Template.Api/Filters/ValidationFilter.cs`) runs before the action. For each action argument it asks DI for `IValidator<T>`, where `T` is the argument's **runtime** type:

```csharp
var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
if (_serviceProvider.GetService(validatorType) is not IValidator validator)
    continue;

var result = await validator.ValidateAsync(
    new ValidationContext<object>(argument),
    context.HttpContext.RequestAborted);
```

When validation fails, the filter short-circuits the request with a `400 Bad Request` whose body is a standard `ValidationProblemDetails`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "instance": "/api/v1/account/login",
  "errors": {
    "Email": ["Email Is Required!"],
    "Password": ["Password Is Required!"]
  },
  "traceId": "0HN7...",
  "timestamp": "2026-01-01T12:00:00.0000000Z"
}
```

`errors` is keyed by DTO property name, and stays PascalCase because the request DTOs use PascalCase property names. `traceId` and `timestamp` are added as extensions, matching the rest of the template's `ProblemDetails` responses.

Because the filter checks the runtime type, it also works for `[FromForm]` actions such as `Register` and `UpdateUserData` — the form DTO is resolved exactly like a JSON body DTO.

### Validation vs. model binding

`[ApiController]` still owns **model binding** failures — malformed JSON, a missing non-nullable field, an unparsable number. Those return a `ValidationProblemDetails` produced by the framework's automatic 400 response. FluentValidation owns the **business rules** (required, email format, confirmation match, and so on). Both paths produce the same response shape, so clients do not need to distinguish them.

## Adding a validator

1. Create the validator in the matching `Core/Validators/...` folder:

```csharp
public class ProductCreateDtoValidator : AbstractValidator<ProductCreateDto>
{
    public ProductCreateDtoValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required!")
            .MaximumLength(200).WithMessage("Name must be 200 characters or fewer.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(x => x.PhoneNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Phone number is required!")
            .PhoneNumberFormat();
    }
}
```

2. That is it. The assembly scan registers it, and the global filter applies it to any controller action that takes a `ProductCreateDto`. The generic `WriteService` also receives it through its optional `IValidator<TCreateDto>` constructor parameter.

3. Add unit tests under `test/Atlas.Template.UnitTests/Validation/` using `TestValidate()`:

```csharp
var result = new ProductCreateDtoValidator().TestValidate(dto);
result.ShouldHaveValidationErrorFor(x => x.Price)
      .WithErrorMessage("Price must be greater than zero.");
```

## Conventions in the existing validators

- Use `Cascade(CascadeMode.Stop)` when a later rule would be meaningless after the first one fails — for example, checking the email format only when the email is not empty.
- Keep the original user-facing message when migrating an annotation, so clients see the same text as before.
- Validate optional fields only when they are supplied:

```csharp
RuleFor(x => x.PhoneNumber!)
    .PhoneNumberFormat()
    .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
```

- Cross-field rules live in the same validator:

```csharp
RuleFor(x => x.PasswordConfirmation)
    .Cascade(CascadeMode.Stop)
    .NotEmpty().WithMessage("Password Confirmation Is Required!")
    .Equal(x => x.Password)
    .WithMessage("Password and Password Confirmation Does not Match!");
```

- `RevokeTokenDto` intentionally has no validator: its refresh token is optional because the controller falls back to the `refreshToken` cookie.

---

**See also:** [07 — Exception Handling](07-exception-handling.md) for how non-validation failures are shaped into `ProblemDetails`.
