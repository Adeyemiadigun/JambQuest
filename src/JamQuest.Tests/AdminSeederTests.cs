using FluentAssertions;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure;
using JamQuest.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace JamQuest.Tests;

public class AdminSeederTests
{
    private const string ValidEmail = "admin@example.com";
    private const string ValidPassword = "StrongPassword123!";
    private const string PasswordHash = "$2a$12$bcrypt-style-hash-for-tests";

    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ILogger<AdminSeeder>> _logger = new();

    [Fact]
    public async Task SeedAsync_WhenConfigIsAbsent_DoesNothing()
    {
        var seeder = CreateSeeder(new SeedAdminOptions());

        await seeder.SeedAsync(CancellationToken.None);

        _userRepository.Verify(
            r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _userRepository.Verify(
            r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SeedAsync_WhenEmailAlreadyExists_DoesNotModifyTheUser()
    {
        var existing = new User(ValidEmail, "existing-hash");
        _userRepository
            .Setup(r => r.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        var seeder = CreateSeeder(new SeedAdminOptions { Email = ValidEmail, Password = ValidPassword });

        await seeder.SeedAsync(CancellationToken.None);

        existing.Role.Should().Be(UserRoles.Student);
        existing.PasswordHash.Should().Be("existing-hash");
        _userRepository.Verify(
            r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SeedAsync_WhenEmailIsNew_CreatesOneAdminAndCommitsOnce()
    {
        User? addedUser = null;
        _userRepository
            .Setup(r => r.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _userRepository
            .Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => addedUser = user)
            .Returns(Task.CompletedTask);
        _passwordHasher
            .Setup(h => h.Hash(ValidPassword))
            .Returns(PasswordHash);
        var seeder = CreateSeeder(new SeedAdminOptions
        {
            Email = "  Admin@Example.COM  ",
            Password = ValidPassword
        });

        await seeder.SeedAsync(CancellationToken.None);

        addedUser.Should().NotBeNull();
        addedUser!.Email.Should().Be(ValidEmail);
        addedUser.Role.Should().Be(UserRoles.Admin);
        addedUser.PasswordHash.Should().Be(PasswordHash);
        addedUser.IsActive.Should().BeTrue();
        _userRepository.Verify(
            r => r.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()),
            Times.Once);
        _passwordHasher.Verify(h => h.Hash(ValidPassword), Times.Once);
        _userRepository.Verify(
            r => r.AddAsync(It.Is<User>(u => u.Role == UserRoles.Admin), It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private AdminSeeder CreateSeeder(SeedAdminOptions options) =>
        new(
            Options.Create(options),
            _userRepository.Object,
            _passwordHasher.Object,
            _unitOfWork.Object,
            _logger.Object);
}
