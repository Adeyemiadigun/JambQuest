using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Infrastructure.Options;
using JamQuest.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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

        var service = CreateService(refreshTokens.Object, users.Object, unitOfWork.Object);

        var response = await service.RefreshAccessTokenAsync(presentedToken);

        response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        response.Token.Should().NotBeNullOrWhiteSpace();

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == "1");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti && !string.IsNullOrWhiteSpace(c.Value));

        var newHash = Hash(response.RefreshToken);
        addedToken.Should().NotBeNull();
        addedToken!.TokenHash.Should().Be(newHash);
        addedToken.IsActive.Should().BeTrue();

        storedToken.IsActive.Should().BeFalse();
        storedToken.ReplacedByTokenHash.Should().Be(newHash);

        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_WithRevokedToken_TriggersReuseDetectionAndRevokesAllUserTokens()
    {
        const string presentedToken = "revoked-refresh-token";
        var storedToken = new RefreshToken(42, Hash(presentedToken), DateTime.UtcNow.AddDays(7));
        storedToken.Revoke();

        var refreshTokens = new Mock<IRefreshTokenRepository>();
        refreshTokens
            .Setup(r => r.GetByTokenHashAsync(Hash(presentedToken), It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);
        refreshTokens
            .Setup(r => r.RevokeAllActiveForUserAsync(42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var users = new Mock<IUserRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = CreateService(refreshTokens.Object, users.Object, unitOfWork.Object);

        var action = async () => await service.RefreshAccessTokenAsync(presentedToken);

        await action.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Invalid or expired refresh token.");

        refreshTokens.Verify(r => r.RevokeAllActiveForUserAsync(42, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Revoke_WhenTokenBelongsToAnotherUser_ThrowsForbidden()
    {
        const string token = "other-users-token";
        var storedToken = new RefreshToken(99, Hash(token), DateTime.UtcNow.AddDays(7));

        var refreshTokens = new Mock<IRefreshTokenRepository>();
        refreshTokens
            .Setup(r => r.GetByTokenHashAsync(Hash(token), It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        var service = CreateService(refreshTokens.Object, Mock.Of<IUserRepository>(), Mock.Of<IUnitOfWork>());

        var action = async () => await service.RevokeRefreshTokenAsync(userId: 1, token);

        await action.Should().ThrowAsync<ForbiddenException>();
        storedToken.IsActive.Should().BeTrue();
    }

    private static JwtService CreateService(
        IRefreshTokenRepository refreshTokens,
        IUserRepository users,
        IUnitOfWork unitOfWork) =>
        new(
            Options.Create(new JwtOptions
            {
                Key = "test-secret-key-at-least-32-bytes-long",
                Issuer = "jamquest-tests",
                Audience = "jamquest-tests",
                AccessTokenExpiryMinutes = 15,
                RefreshTokenExpiryDays = 7
            }),
            refreshTokens,
            users,
            unitOfWork,
            NullLogger<JwtService>.Instance);

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
