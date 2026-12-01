using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Auth.Commands;
using JamQuest.Application.Features.Auth.Interfaces;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Services;
using Moq;

namespace JamQuest.Tests;

public class AuthHandlersTests
{
    [Fact]
    public async Task Register_SavesUserBeforeGeneratingTokens_SoUserIdIsAssigned()
    {
        User? capturedUser = null;
        int? userIdSeenDuringTokenGen = null;

        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        users.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => capturedUser = u)
            .Returns(Task.CompletedTask);

        var saveCallCount = 0;
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<AuthResponse>>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<AuthResponse>>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                saveCallCount++;
                if (saveCallCount == 1 && capturedUser is not null)
                    EntityTestHelpers.SetId(capturedUser, 77); // Simulate Postgres identity generation
            })
            .ReturnsAsync(1);

        var authService = new Mock<IAuthService>();
        authService
            .Setup(s => s.GenerateTokensAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => userIdSeenDuringTokenGen = u.Id)
            .ReturnsAsync((User u, CancellationToken _) => new AuthResponse("jwt", "refresh", u.Email, u.Id, DateTime.UtcNow.AddMinutes(15)));

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hash("StrongPass123!")).Returns("hashed");

        var handler = new RegisterUserCommandHandler(users.Object, authService.Object, hasher.Object, unitOfWork.Object);

        var response = await handler.Handle(new RegisterUserCommand("  Alice@Example.COM ", "StrongPass123!"), CancellationToken.None);

        userIdSeenDuringTokenGen.Should().Be(77);
        response.UserId.Should().Be(77);
        response.Email.Should().Be("alice@example.com");
        saveCallCount.Should().Be(2);
    }

    [Fact]
    public async Task Register_WithMixedCaseExistingEmail_ThrowsConflict()
    {
        var existing = new User("alice@example.com", "hash");
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var handler = new RegisterUserCommandHandler(
            users.Object,
            Mock.Of<IAuthService>(),
            Mock.Of<IPasswordHasher>(),
            Mock.Of<IUnitOfWork>());

        var action = async () => await handler.Handle(new RegisterUserCommand("ALICE@Example.com", "StrongPass123!"), CancellationToken.None);

        await action.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Login_NormalizesEmailAndRejectsDeactivatedUser()
    {
        var user = new User("alice@example.com", "hash");
        user.Deactivate();

        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("StrongPass123!", "hash")).Returns(true);

        var handler = new LoginUserCommandHandler(
            users.Object,
            Mock.Of<IAuthService>(),
            hasher.Object,
            Mock.Of<IUnitOfWork>());

        var action = async () => await handler.Handle(new LoginUserCommand("Alice@Example.com", "StrongPass123!"), CancellationToken.None);

        await action.Should().ThrowAsync<AuthenticationException>();
        hasher.Verify(h => h.Verify("StrongPass123!", "hash"), Times.Once);
    }

    [Fact]
    public async Task Login_WhenUserNotFound_RunsDummyPasswordVerifyForTimingMitigation()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var handler = new LoginUserCommandHandler(
            users.Object,
            Mock.Of<IAuthService>(),
            hasher.Object,
            Mock.Of<IUnitOfWork>());

        var action = async () => await handler.Handle(new LoginUserCommand("missing@example.com", "Password123!"), CancellationToken.None);

        await action.Should().ThrowAsync<AuthenticationException>();
        hasher.Verify(h => h.Verify("Password123!", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public void PasswordHasher_UsesWorkFactor12AndHandlesInvalidHashGracefully()
    {
        var hasher = new PasswordHasher();

        var hash = hasher.Hash("StrongPassword123!");

        hash.Should().Contain("$12$");
        hasher.Verify("StrongPassword123!", hash).Should().BeTrue();
        hasher.Verify("WrongPassword", hash).Should().BeFalse();
        hasher.Verify("StrongPassword123!", "not-a-bcrypt-hash").Should().BeFalse();
    }
}
