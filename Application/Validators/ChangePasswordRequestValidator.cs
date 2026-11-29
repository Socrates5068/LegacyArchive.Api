using FluentValidation;
using LegacyArchive.Application.DTOs.Auth;
using LegacyArchive.Application.Security;

namespace LegacyArchive.Application.Validators;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
                .WithMessage("Current password is required.");

        RuleFor(x => x.NewPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
                .WithMessage("New password is required.")
            .MinimumLength(PasswordPolicy.MinLength)
                .WithMessage($"New password must have at least {PasswordPolicy.MinLength} characters.")
            .NotEqual(x => x.CurrentPassword)
                .WithMessage("New password must be different from the current password.");
    }
}
