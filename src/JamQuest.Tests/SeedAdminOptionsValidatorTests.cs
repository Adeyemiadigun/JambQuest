using FluentAssertions;
using JamQuest.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace JamQuest.Tests;

public class SeedAdminOptionsValidatorTests
{
    private readonly SeedAdminOptionsValidator _validator = new();

    [Fact]
    public void Validate_WhenBothValuesAreAbsent_ReturnsSuccess()
    {
        var result = _validator.Validate("SeedAdmin", new SeedAdminOptions());

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WhenOnlyEmailIsPresent_ReturnsFailure()
    {
        var options = new SeedAdminOptions { Email = "admin@example.com" };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("SeedAdmin:Password");
    }

    [Fact]
    public void Validate_WhenOnlyPasswordIsPresent_ReturnsFailure()
    {
        var options = new SeedAdminOptions { Password = "StrongPassword123!" };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("SeedAdmin:Email");
    }

    [Fact]
    public void Validate_WhenEmailIsMalformed_ReturnsFailure()
    {
        var options = new SeedAdminOptions { Email = "not-an-email", Password = "StrongPassword123!" };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("SeedAdmin:Email");
    }

    [Fact]
    public void Validate_WhenEmailHasSurroundingWhitespace_ReturnsSuccess()
    {
        var options = new SeedAdminOptions
        {
            Email = "  admin@example.com  ",
            Password = "StrongPassword123!"
        };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WhenPasswordIsShorterThanEightCharacters_ReturnsFailure()
    {
        var options = new SeedAdminOptions { Email = "admin@example.com", Password = "short" };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("SeedAdmin:Password");
    }

    [Fact]
    public void Validate_WhenBothValuesAreValid_ReturnsSuccess()
    {
        var options = new SeedAdminOptions { Email = "admin@example.com", Password = "StrongPassword123!" };

        var result = _validator.Validate("SeedAdmin", options);

        result.Succeeded.Should().BeTrue();
    }
}
