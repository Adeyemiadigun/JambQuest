using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.AdminStudents.Queries;
using JamQuest.Application.Features.AdminStudents.Validators;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Domain.Services;

namespace JamQuest.Tests;

public class StudentActivityStatusTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    public void Classify_WithinActiveWindowIsActive(int daysAgo) =>
        StudentActivityStatus.Classify(UtcNow.AddDays(-daysAgo), UtcNow, hasActivity: true)
            .Should().Be(StudentActivityStatus.Active);

    [Theory]
    [InlineData(8)]
    [InlineData(20)]
    [InlineData(30)]
    public void Classify_BetweenWindowsIsIdle(int daysAgo) =>
        StudentActivityStatus.Classify(UtcNow.AddDays(-daysAgo), UtcNow, hasActivity: true)
            .Should().Be(StudentActivityStatus.Idle);

    [Theory]
    [InlineData(31)]
    [InlineData(400)]
    public void Classify_BeyondIdleWindowIsDormant(int daysAgo) =>
        StudentActivityStatus.Classify(UtcNow.AddDays(-daysAgo), UtcNow, hasActivity: true)
            .Should().Be(StudentActivityStatus.Dormant);

    [Fact]
    public void Classify_NeverSeenButHasAttemptsIsDormant() =>
        StudentActivityStatus.Classify(null, UtcNow, hasActivity: true)
            .Should().Be(StudentActivityStatus.Dormant);

    [Fact]
    public void Classify_NeverSeenWithoutActivityIsNeverActive() =>
        StudentActivityStatus.Classify(null, UtcNow, hasActivity: false)
            .Should().Be(StudentActivityStatus.NeverActive);

    [Fact]
    public void Classify_RequiresUtcTimestamp()
    {
        var act = () => StudentActivityStatus.Classify(
            UtcNow.AddDays(-1),
            new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Local),
            hasActivity: true);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("all", true)]
    [InlineData("active", true)]
    [InlineData("never_active", true)]
    [InlineData("sleeping", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidFilter_AcceptsOnlyKnownBuckets(string? status, bool expected) =>
        StudentActivityStatus.IsValidFilter(status).Should().Be(expected);
}

public class UserRecordActivityTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void RecordActivity_SetsLastActiveWhenMissing()
    {
        var user = new User("student@example.com", "hash");

        user.RecordActivity(UtcNow);

        user.LastActiveAt.Should().Be(UtcNow);
    }

    [Fact]
    public void RecordActivity_DoesNotMoveBackwards()
    {
        var user = new User("student@example.com", "hash");
        user.RecordActivity(UtcNow);

        user.RecordActivity(UtcNow.AddMinutes(-30));

        user.LastActiveAt.Should().Be(UtcNow);
    }

    [Fact]
    public void RecordActivity_MovesForward()
    {
        var user = new User("student@example.com", "hash");
        user.RecordActivity(UtcNow.AddMinutes(-30));

        user.RecordActivity(UtcNow);

        user.LastActiveAt.Should().Be(UtcNow);
    }

    [Fact]
    public void RecordActivity_RequiresUtcTimestamp()
    {
        var user = new User("student@example.com", "hash");

        var act = () => user.RecordActivity(
            new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Unspecified));

        act.Should().Throw<ArgumentException>();
    }
}

public class AdminStudentRosterQueryTests
{
    [Fact]
    public async Task Handle_RejectsUnknownStatus()
    {
        var handler = new GetAdminStudentRosterQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(new GetAdminStudentRosterQuery(Status: "sleeping"), default);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidFilter");
    }

    [Fact]
    public async Task Handle_RejectsUnknownSort()
    {
        var handler = new GetAdminStudentRosterQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(new GetAdminStudentRosterQuery(Sort: "alphabetical"), default);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidSort");
    }

    [Fact]
    public async Task Handle_RejectsUnknownDirection()
    {
        var handler = new GetAdminStudentRosterQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(new GetAdminStudentRosterQuery(Direction: "sideways"), default);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidDirection");
    }

    [Fact]
    public async Task Handle_ClampsPagingAndTrimsSearch()
    {
        var repository = new FakeAdminStudentRepository();
        var handler = new GetAdminStudentRosterQueryHandler(repository);

        await handler.Handle(
            new GetAdminStudentRosterQuery(Search: "  student@  ", Page: 0, PageSize: 500),
            default);

        repository.RosterFilter.Should().NotBeNull();
        repository.RosterFilter!.Page.Should().Be(1);
        repository.RosterFilter.PageSize.Should().Be(100);
        repository.RosterFilter.Search.Should().Be("student@");
        repository.RosterFilter.Status.Should().Be(StudentActivityStatus.All);
    }

    [Fact]
    public async Task Handle_PassesUtcNow()
    {
        var repository = new FakeAdminStudentRepository();
        var handler = new GetAdminStudentRosterQueryHandler(repository);

        await handler.Handle(new GetAdminStudentRosterQuery(), default);

        repository.RosterNowUtc!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }
}

public class AdminStudentSummaryQueryTests
{
    [Fact]
    public async Task Handle_ThrowsWhenStudentMissing()
    {
        var handler = new GetAdminStudentSummaryQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(new GetAdminStudentSummaryQuery(99), default);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_RejectsInvertedRange()
    {
        var handler = new GetAdminStudentSummaryQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(
            new GetAdminStudentSummaryQuery(
                1,
                new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)),
            default);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidFilter");
    }

    [Fact]
    public async Task Handle_DefaultsToLastThirtyDays()
    {
        var repository = new FakeAdminStudentRepository
        {
            Summary = BuildSummary()
        };
        var handler = new GetAdminStudentSummaryQueryHandler(repository);

        await handler.Handle(new GetAdminStudentSummaryQuery(1), default);

        repository.SummaryFromUtc.Should().NotBeNull();
        repository.SummaryToUtc.Should().NotBeNull();
        (repository.SummaryToUtc!.Value - repository.SummaryFromUtc!.Value).Days.Should().Be(30);
    }

    private static AdminStudentSummaryDto BuildSummary() => new(
        new AdminStudentProfileDto(
            1,
            "student@example.com",
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            null,
            true,
            StudentActivityStatus.Active,
            0,
            0),
        new AdminStudentTotalsDto(0, 0, 0, 0, 0, 0, 0),
        [],
        [],
        [],
        new ErrorTaxonomyDto(0, false, null, []),
        [],
        [],
        new DateTime(2026, 11, 9, 0, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc));
}

public class AdminStudentEngagementQueryTests
{
    [Theory]
    [InlineData(6)]
    [InlineData(91)]
    [InlineData(0)]
    public async Task Handle_RejectsDaysOutsideRange(int days)
    {
        var handler = new GetAdminStudentEngagementQueryHandler(new FakeAdminStudentRepository());

        var act = () => handler.Handle(new GetAdminStudentEngagementQuery(days), default);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidFilter");
    }

    [Theory]
    [InlineData(7)]
    [InlineData(30)]
    [InlineData(90)]
    public async Task Handle_AcceptsDaysInsideRange(int days)
    {
        var repository = new FakeAdminStudentRepository();
        var handler = new GetAdminStudentEngagementQueryHandler(repository);

        var result = await handler.Handle(new GetAdminStudentEngagementQuery(days), default);

        result.Should().NotBeNull();
        repository.EngagementDays.Should().Be(days);
    }
}

public class AdminStudentValidatorTests
{
    [Fact]
    public async Task RosterValidator_RejectsBadInput()
    {
        var validator = new GetAdminStudentRosterQueryValidator();

        (await validator.ValidateAsync(new GetAdminStudentRosterQuery(Status: "sleeping"))).IsValid
            .Should().BeFalse();
        (await validator.ValidateAsync(new GetAdminStudentRosterQuery(Page: 0))).IsValid
            .Should().BeFalse();
        (await validator.ValidateAsync(new GetAdminStudentRosterQuery(PageSize: 101))).IsValid
            .Should().BeFalse();
        (await validator.ValidateAsync(new GetAdminStudentRosterQuery(Sort: "alphabetical"))).IsValid
            .Should().BeFalse();
        (await validator.ValidateAsync(new GetAdminStudentRosterQuery(Direction: "sideways"))).IsValid
            .Should().BeFalse();
    }

    [Fact]
    public async Task RosterValidator_AcceptsDefaults()
    {
        var validator = new GetAdminStudentRosterQueryValidator();

        (await validator.ValidateAsync(new GetAdminStudentRosterQuery())).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task SummaryValidator_RejectsBadInput()
    {
        var validator = new GetAdminStudentSummaryQueryValidator();

        (await validator.ValidateAsync(new GetAdminStudentSummaryQuery(0))).IsValid
            .Should().BeFalse();
        (await validator.ValidateAsync(new GetAdminStudentSummaryQuery(
            1,
            new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)))).IsValid
            .Should().BeFalse();
    }

    [Theory]
    [InlineData(6, false)]
    [InlineData(30, true)]
    [InlineData(91, false)]
    public async Task EngagementValidator_EnforcesDayRange(int days, bool expected)
    {
        var validator = new GetAdminStudentEngagementQueryValidator();

        (await validator.ValidateAsync(new GetAdminStudentEngagementQuery(days))).IsValid
            .Should().Be(expected);
    }
}

internal sealed class FakeAdminStudentRepository : IAdminStudentRepository
{
    public AdminStudentRosterFilter? RosterFilter { get; private set; }
    public DateTime? RosterNowUtc { get; private set; }
    public int? SummaryUserId { get; private set; }
    public DateTime? SummaryFromUtc { get; private set; }
    public DateTime? SummaryToUtc { get; private set; }
    public int? EngagementDays { get; private set; }

    public AdminStudentSummaryDto? Summary { get; set; }

    public Task<PagedResult<AdminStudentRowDto>> GetRosterAsync(
        AdminStudentRosterFilter filter,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        RosterFilter = filter;
        RosterNowUtc = utcNow;
        return Task.FromResult(PagedResult<AdminStudentRowDto>.Empty(filter.Page, filter.PageSize));
    }

    public Task<AdminStudentSummaryDto?> GetSummaryAsync(
        int userId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default)
    {
        SummaryUserId = userId;
        SummaryFromUtc = fromUtc;
        SummaryToUtc = toUtc;
        return Task.FromResult(Summary);
    }

    public Task<AdminStudentEngagementDto> GetEngagementAsync(
        int days,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        EngagementDays = days;
        return Task.FromResult(new AdminStudentEngagementDto(
            days, utcNow, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, []));
    }
}
