using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace JamQuest.Tests;

public class JwtServiceTests
{
    [Fact]
    public async Task Refresh_RotatesTokenAndRevokesThePresentedOne()
    {
        const string presentedToken = "presented-refresh-token";
        var presentedHash = Hash(presentedToken);

        var user = new User("student@example.com", "hash");
        EntityTestHelpers.SetId(user, 1);

        var storedToken = new RefreshToken(user.Id, presentedHash, DateTime.UtcNow.AddDays(7));

        var refreshTokens = new Mock<IRefreshTokenRepository>();
        refreshTokens
            .Setup(r => r.GetByTokenHashAsync(presentedHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        RefreshToken? addedToken = null;
        refreshTokens
            .Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => addedToken = token)
            .Returns(Task.CompletedTask);
        var users = new Mock<IUserRepository>();
        users
            .Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new JwtService(BuildConfiguration(), refreshTokens.Object, users.Object, unitOfWork.Object);

        var response = await service.RefreshAccessTokenAsync(presentedToken);

        response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        response.Token.Should().NotBeNullOrWhiteSpace();

        var newHash = Hash(response.RefreshToken);
        addedToken.Should().NotBeNull();
        addedToken!.TokenHash.Should().Be(newHash);
        addedToken.IsActive.Should().BeTrue();

        storedToken.IsActive.Should().BeFalse();
        storedToken.ReplacedByTokenHash.Should().Be(newHash);

        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_WithRevokedToken_IsRejected()
    {
        const string presentedToken = "revoked-refresh-token";
        var storedToken = new RefreshToken(1, Hash(presentedToken), DateTime.UtcNow.AddDays(7));
        storedToken.Revoke();

        var refreshTokens = new Mock<IRefreshTokenRepository>();
        refreshTokens
            .Setup(r => r.GetByTokenHashAsync(Hash(presentedToken), It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        var users = new Mock<IUserRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new JwtService(BuildConfiguration(), refreshTokens.Object, users.Object, unitOfWork.Object);

        var action = async () => await service.RefreshAccessTokenAsync(presentedToken);

        await action.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Invalid or expired refresh token.");
    }

    private static IConfiguration BuildConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-secret-key-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "jamquest-tests",
                ["Jwt:Audience"] = "jamquest-tests",
                ["Jwt:AccessTokenExpiryMinutes"] = "15",
                ["Jwt:RefreshTokenExpiryDays"] = "7"
            })
            .Build();

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
