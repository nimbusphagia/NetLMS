using FluentValidation;
using NetLMS.Domain.Accounts;

namespace NetLMS.Application.Accounts;

public sealed record LoginRequest(string? Username, string? Password);

public sealed record PasswordChangeRequest(string? CurrentPassword, string? NewPassword);

public sealed record PasswordResetRequest(string? NewPassword);

public sealed record RegistrationRequest(string? OrganizationName, string? Username, string? FullName, string? Password);

public sealed record AccountCreateRequest(string? Username, string? FullName, string? Password, AccountRole? Role, long? InstitutionId);

public sealed record AccountUpdateRequest(string? FullName, AccountRole? Role, long? InstitutionId);

internal sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Password).NotEmpty().MaximumLength(72);
    }
}

internal sealed class PasswordChangeRequestValidator : AbstractValidator<PasswordChangeRequest>
{
    public PasswordChangeRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty().MaximumLength(72);
        RuleFor(request => request.NewPassword).NotEmpty().Length(8, 72);
    }
}

internal sealed class PasswordResetRequestValidator : AbstractValidator<PasswordResetRequest>
{
    public PasswordResetRequestValidator()
    {
        RuleFor(request => request.NewPassword).NotEmpty().Length(8, 72);
    }
}

internal sealed class RegistrationRequestValidator : AbstractValidator<RegistrationRequest>
{
    public RegistrationRequestValidator()
    {
        RuleFor(request => request.OrganizationName).NotEmpty().MaximumLength(255);
        RuleFor(request => request.Username).NotEmpty().MaximumLength(100);
        RuleFor(request => request.FullName).NotEmpty().MaximumLength(255);
        RuleFor(request => request.Password).NotEmpty().Length(8, 72);
    }
}

internal sealed class AccountCreateRequestValidator : AbstractValidator<AccountCreateRequest>
{
    public AccountCreateRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty().MaximumLength(100);
        RuleFor(request => request.FullName).NotEmpty().MaximumLength(255);
        RuleFor(request => request.Password).NotEmpty().Length(8, 72);
        RuleFor(request => request.Role).NotNull();
    }
}

internal sealed class AccountUpdateRequestValidator : AbstractValidator<AccountUpdateRequest>
{
    public AccountUpdateRequestValidator()
    {
        RuleFor(request => request.FullName).NotEmpty().MaximumLength(255);
        RuleFor(request => request.Role).NotNull();
    }
}
