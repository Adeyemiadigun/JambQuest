using System.Text.Json;
using FluentAssertions;
using JamQuest.API.Middleware;
using JamQuest.Application.Behaviors;
using JamQuest.Application.Features.Analytics.Queries;
using JamQuest.Application.Features.Analytics.Validators;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Attempts.Validators;
using JamQuest.Application.Features.Auth.Commands;
using JamQuest.Application.Features.Auth.Validators;
using JamQuest.Application.Features.Reports.Commands;
using JamQuest.Application.Features.Reports.Validators;
using JamQuest.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace JamQuest.Tests;

public class ValidatorAndMiddlewareTests
{
    [Fact]
    public async Task RegisterValidator_RejectsWeakOrOverlongPasswordsAndInvalidEmails()
    {
        var validator = new RegisterUserCommandValidator();

        var shortPass = await validator.ValidateAsync(new RegisterUserCommand("bad-email", "123456"));
        shortPass.IsValid.Should().BeFalse();
        shortPass.Errors.Should().Contain(e => e.PropertyName == "Email");
        shortPass.Errors.Should().Contain(e => e.PropertyName == "Password");

        var overlongPass = await validator.ValidateAsync(new RegisterUserCommand("a@b.com", new string('a', 73)));
        overlongPass.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task SubmitAnswersValidator_RejectsEmptyOrDuplicateQuestionIds()
    {
        var validator = new SubmitAttemptAnswersCommandValidator();

        var empty = await validator.ValidateAsync(new SubmitAttemptAnswersCommand(1, 5, []));
        empty.IsValid.Should().BeFalse();

        var duplicate = await validator.ValidateAsync(new SubmitAttemptAnswersCommand(1, 5, [new(10, 1), new(10, 2)]));
        duplicate.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task SubmitAnswersValidator_RejectsInvalidTiming()
    {
        var validator = new SubmitAttemptAnswersCommandValidator();

        var negative = await validator.ValidateAsync(new SubmitAttemptAnswersCommand(
            1,
            5,
            [new SubmitAnswerDto(10, 100, -1)]));
        negative.IsValid.Should().BeFalse();

        var validMissingTiming = await validator.ValidateAsync(new SubmitAttemptAnswersCommand(
            1,
            5,
            [new SubmitAnswerDto(10, 100, 0)]));
        validMissingTiming.IsValid.Should().BeTrue();

        var validTimed = await validator.ValidateAsync(new SubmitAttemptAnswersCommand(
            1,
            5,
            [new SubmitAnswerDto(10, 100, 39)]));
        validTimed.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ReportAndAnalyticsValidators_EnforceAllowedReasonsAndBounds()
    {
        var reportValidator = new ReportQuestionCommandValidator();
        (await reportValidator.ValidateAsync(new ReportQuestionCommand(1, 10, "invalid", null))).IsValid.Should().BeFalse();
        (await reportValidator.ValidateAsync(new ReportQuestionCommand(1, 10, "wrong_answer", "Typo in option B"))).IsValid.Should().BeTrue();

        var hotValidator = new GetHotTopicsQueryValidator();
        (await hotValidator.ValidateAsync(new GetHotTopicsQuery(1, 0))).IsValid.Should().BeFalse();
        (await hotValidator.ValidateAsync(new GetHotTopicsQuery(1, 100))).IsValid.Should().BeFalse();
        (await hotValidator.ValidateAsync(new GetHotTopicsQuery(1, 10))).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidationBehavior_ThrowsDomainValidationExceptionWithPerFieldErrors()
    {
        var behavior = new ValidationBehavior<RegisterUserCommand, object>([new RegisterUserCommandValidator()]);

        var action = async () => await behavior.Handle(
            new RegisterUserCommand("invalid", "short"),
            _ => Task.FromResult<object>(new()),
            CancellationToken.None);

        var ex = (await action.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Errors.Should().ContainKey("Email").And.ContainKey("Password");
    }

    [Fact]
    public async Task ExceptionHandlingMiddleware_MapsValidationForbiddenConflictAndUnknownToProblemDetails()
    {
        // Validation -> 400 ValidationProblemDetails
        var (status400, contentType400, body400) = await InvokeMiddlewareAsync(new DomainValidationException(
            new Dictionary<string, string[]> { ["Email"] = ["Invalid email format."] }));
        status400.Should().Be(StatusCodes.Status400BadRequest);
        contentType400.Should().StartWith("application/problem+json");
        body400.Should().Contain("validation-error").And.Contain("Invalid email format.").And.Contain("traceId");

        // Forbidden -> 403
        var (status403, contentType403, body403) = await InvokeMiddlewareAsync(new ForbiddenException("Access denied."));
        status403.Should().Be(StatusCodes.Status403Forbidden);
        contentType403.Should().StartWith("application/problem+json");
        body403.Should().Contain("forbidden");

        // Conflict -> 409
        var (status409, contentType409, body409) = await InvokeMiddlewareAsync(new ConflictException("Already exists."));
        status409.Should().Be(StatusCodes.Status409Conflict);
        contentType409.Should().StartWith("application/problem+json");
        body409.Should().Contain("conflict");

        // JsonException -> 400
        var (statusJson, contentTypeJson, _) = await InvokeMiddlewareAsync(new JsonException("Unexpected token"));
        statusJson.Should().Be(StatusCodes.Status400BadRequest);
        contentTypeJson.Should().StartWith("application/problem+json");

        // Authentication -> 401
        var (status401, contentType401, body401) = await InvokeMiddlewareAsync(new AuthenticationException("Invalid credentials."));
        status401.Should().Be(StatusCodes.Status401Unauthorized);
        contentType401.Should().StartWith("application/problem+json");
        body401.Should().Contain("unauthorized");

        // System.UnauthorizedAccessException (non-auth IO error) -> 500 without leaking message
        var (statusSysUnauth, contentTypeSysUnauth, bodySysUnauth) = await InvokeMiddlewareAsync(new UnauthorizedAccessException("Access to C:\\secret denied"));
        statusSysUnauth.Should().Be(StatusCodes.Status500InternalServerError);
        contentTypeSysUnauth.Should().StartWith("application/problem+json");
        bodySysUnauth.Should().NotContain("C:\\secret");

        // Unhandled -> 500 without leaking internal exception message
        var (status500, contentType500, body500) = await InvokeMiddlewareAsync(new InvalidOperationException("SECRET_DB_INTERNAL"));
        status500.Should().Be(StatusCodes.Status500InternalServerError);
        contentType500.Should().StartWith("application/problem+json");
        body500.Should().NotContain("SECRET_DB_INTERNAL");
    }

    [Theory]
    [InlineData("day", "practice", "all", true)]
    [InlineData("week", "mock", "passed", true)]
    [InlineData("month", "all", "failed", true)]
    [InlineData("hour", "practice", "all", false)]
    [InlineData("day", "drill", "all", false)]
    [InlineData("day", "practice", "perfect", false)]
    public async Task ScoreTrendValidator_ChecksGranularityAttemptTypeAndOutcome(
        string granularity,
        string attemptType,
        string outcome,
        bool expectedValid)
    {
        var validator = new GetScoreTrendQueryValidator();

        var result = await validator.ValidateAsync(
            new GetScoreTrendQuery(1, null, null, null, null, granularity, attemptType, outcome));

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public async Task ScoreTrendValidator_RequiresSubjectWhenTopicSuppliedAndRejectsInvertedRange()
    {
        var validator = new GetScoreTrendQueryValidator();

        var missingSubject = await validator.ValidateAsync(
            new GetScoreTrendQuery(1, null, 21, null, null, "day", "practice", "all"));
        missingSubject.IsValid.Should().BeFalse();
        missingSubject.Errors.Should().Contain(e => e.PropertyName == "SubjectId");

        var invertedRange = await validator.ValidateAsync(
            new GetScoreTrendQuery(
                1,
                null,
                null,
                new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                "day",
                "practice",
                "all"));
        invertedRange.IsValid.Should().BeFalse();
        invertedRange.Errors.Should().Contain(e => e.PropertyName == "FromUtc");
    }

    [Fact]
    public async Task AttemptVolumeAccuracyAndStudyTimeValidators_ShareTheSameFilterRules()
    {
        var volume = new GetAttemptVolumeQueryValidator();
        var accuracy = new GetAccuracyTrendQueryValidator();
        var studyTime = new GetStudyTimeQueryValidator();

        (await volume.ValidateAsync(new GetAttemptVolumeQuery(1, null, 5, null, null, "day", "practice")))
            .IsValid.Should().BeFalse();
        (await accuracy.ValidateAsync(new GetAccuracyTrendQuery(1, null, 5, null, null, "day", "practice")))
            .IsValid.Should().BeFalse();
        (await studyTime.ValidateAsync(new GetStudyTimeQuery(1, null, 5, null, null, "day", "practice")))
            .IsValid.Should().BeFalse();

        (await volume.ValidateAsync(new GetAttemptVolumeQuery(1, 2, null, null, null, "week", "mock")))
            .IsValid.Should().BeTrue();
        (await accuracy.ValidateAsync(new GetAccuracyTrendQuery(1, 2, null, null, null, "week", "mock")))
            .IsValid.Should().BeTrue();
        (await studyTime.ValidateAsync(new GetStudyTimeQuery(1, 2, null, null, null, "week", "mock")))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task MasteryByTopicValidator_RejectsInvertedRangeButAllowsUnfilteredQuery()
    {
        var validator = new GetMasteryByTopicQueryValidator();

        (await validator.ValidateAsync(new GetMasteryByTopicQuery(1, null, null, null)))
            .IsValid.Should().BeTrue();

        var inverted = await validator.ValidateAsync(
            new GetMasteryByTopicQuery(
                1,
                null,
                new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        inverted.IsValid.Should().BeFalse();
        inverted.Errors.Should().Contain(e => e.PropertyName == "FromUtc");
    }

    private static async Task<(int StatusCode, string? ContentType, string Body)> InvokeMiddlewareAsync(Exception exceptionToThrow)
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = "test-trace-123"
        };
        context.Request.Path = "/api/v1/test";
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exceptionToThrow,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();

        return (context.Response.StatusCode, context.Response.ContentType, body);
    }
}
