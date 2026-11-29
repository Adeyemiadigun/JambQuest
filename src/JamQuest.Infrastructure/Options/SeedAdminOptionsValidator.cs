using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace JamQuest.Infrastructure.Options;

public sealed class SeedAdminOptionsValidator : IValidateOptions<SeedAdminOptions>
{
    private const int MinimumPasswordLength = 8;

    public ValidateOptionsResult Validate(string? name, SeedAdminOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var hasEmail = !string.IsNullOrWhiteSpace(options.Email);
        var hasPassword = !string.IsNullOrWhiteSpace(options.Password);

        if (!hasEmail && !hasPassword)
            return ValidateOptionsResult.Success;

        if (!hasEmail)
            return ValidateOptionsResult.Fail(
                "SeedAdmin:Email is required when SeedAdmin:Password is configured.");

        if (!hasPassword)
            return ValidateOptionsResult.Fail(
                "SeedAdmin:Password is required when SeedAdmin:Email is configured.");

        if (!new EmailAddressAttribute().IsValid(options.Email))
            return ValidateOptionsResult.Fail("SeedAdmin:Email must be a valid email address.");

        if (options.Password.Length < MinimumPasswordLength)
            return ValidateOptionsResult.Fail(
                $"SeedAdmin:Password must be at least {MinimumPasswordLength} characters long.");

        return ValidateOptionsResult.Success;
    }
}
