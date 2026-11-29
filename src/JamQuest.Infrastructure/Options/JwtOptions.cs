using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JamQuest.Infrastructure.Options;

public sealed class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";

    [Required(ErrorMessage = "Jwt:Key must be configured.")]
    public string Key { get; set; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Issuer must be configured.")]
    public string Issuer { get; set; } = "jamquest";

    [Required(ErrorMessage = "Jwt:Audience must be configured.")]
    public string Audience { get; set; } = "jamquest-app";

    [Range(1, 1440, ErrorMessage = "Jwt:AccessTokenExpiryMinutes must be between 1 and 1440.")]
    public int AccessTokenExpiryMinutes { get; set; } = 15;

    [Range(1, 90, ErrorMessage = "Jwt:RefreshTokenExpiryDays must be between 1 and 90.")]
    public int RefreshTokenExpiryDays { get; set; } = 7;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Key) || Encoding.UTF8.GetByteCount(Key) < 32)
        {
            yield return new ValidationResult(
                "Jwt:Key must be configured and at least 32 UTF-8 bytes long.",
                [nameof(Key)]);
        }
    }
}
