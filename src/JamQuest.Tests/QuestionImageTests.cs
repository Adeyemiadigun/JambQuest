using FluentAssertions;
using JamQuest.Application.Features.Questions.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using Moq;

namespace JamQuest.Tests;

public class QuestionImageTests
{
    private static readonly byte[] ValidPngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    [Fact]
    public async Task AttachImage_UploadsAndStoresReturnedUrl()
    {
        var question = BuildQuestion();
        var repository = new Mock<IQuestionRepository>();
        repository
            .Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(question);

        var storage = new Mock<IImageStorageService>();
        storage
            .Setup(s => s.UploadImageAsync(
                It.IsAny<Stream>(),
                "diagram.png",
                "image/png",
                "42",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredImage(
                "https://res.cloudinary.com/demo/image/upload/v1/jamquest/questions/42.png",
                "jamquest/questions/42"));

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new AttachQuestionImageCommandHandler(repository.Object, storage.Object, unitOfWork.Object);

        using var stream = new MemoryStream(ValidPngBytes);
        var url = await handler.Handle(
            new AttachQuestionImageCommand(42, stream, "diagram.png", "image/png"),
            CancellationToken.None);

        url.Should().Be("https://res.cloudinary.com/demo/image/upload/v1/jamquest/questions/42.png");
        question.ImageUrl.Should().Be(url);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AttachImage_ThrowsWhenQuestionDoesNotExist()
    {
        var repository = new Mock<IQuestionRepository>();
        repository
            .Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Question?)null);

        var handler = new AttachQuestionImageCommandHandler(
            repository.Object,
            Mock.Of<IImageStorageService>(),
            Mock.Of<IUnitOfWork>());

        using var stream = new MemoryStream(ValidPngBytes);
        var act = () => handler.Handle(
            new AttachQuestionImageCommand(99, stream, "diagram.png", "image/png"),
            CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AttachImage_RejectsInvalidMagicBytesEvenWithPngExtension()
    {
        var storage = new Mock<IImageStorageService>();
        var handler = new AttachQuestionImageCommandHandler(
            Mock.Of<IQuestionRepository>(),
            storage.Object,
            Mock.Of<IUnitOfWork>());

        using var stream = new MemoryStream("<html><script>alert(1)</script></html>"u8.ToArray());
        var act = () => handler.Handle(
            new AttachQuestionImageCommand(1, stream, "fake.png", "image/png"),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "InvalidImageSignature");
        storage.Verify(
            s => s.UploadImageAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AttachImage_RejectsUnsupportedFileTypeBeforeUploading()
    {
        var repository = new Mock<IQuestionRepository>();
        var storage = new Mock<IImageStorageService>();

        var handler = new AttachQuestionImageCommandHandler(
            repository.Object,
            storage.Object,
            Mock.Of<IUnitOfWork>());

        using var stream = new MemoryStream(ValidPngBytes);
        var act = () => handler.Handle(
            new AttachQuestionImageCommand(1, stream, "notes.txt", "text/plain"),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>();
        storage.Verify(
            s => s.UploadImageAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AttachImage_RejectsEmptyStream()
    {
        var handler = new AttachQuestionImageCommandHandler(
            Mock.Of<IQuestionRepository>(),
            Mock.Of<IImageStorageService>(),
            Mock.Of<IUnitOfWork>());

        using var stream = new MemoryStream();
        var act = () => handler.Handle(
            new AttachQuestionImageCommand(1, stream, "diagram.png", "image/png"),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>();
    }

    [Fact]
    public void AttachImage_TrimsUrlAndRemoveImageClearsIt()
    {
        var question = BuildQuestion();

        question.AttachImage("  https://cdn.example.com/q.png  ");

        question.ImageUrl.Should().Be("https://cdn.example.com/q.png");

        question.RemoveImage();

        question.ImageUrl.Should().BeNull();
    }

    [Fact]
    public void AttachImage_RejectsBlankOverlongAndNonHttpsUrls()
    {
        var question = BuildQuestion();

        var blank = () => question.AttachImage("   ");
        blank.Should().Throw<ArgumentException>();

        var tooLong = () => question.AttachImage("https://cdn.example.com/" + new string('a', 500));
        tooLong.Should().Throw<ArgumentException>();

        var javascript = () => question.AttachImage("javascript:alert(1)");
        javascript.Should().Throw<ArgumentException>();

        var http = () => question.AttachImage("http://169.254.169.254/latest/meta-data/");
        http.Should().Throw<ArgumentException>();
    }

    private static Question BuildQuestion() => new(
        subtopicId: 1,
        questionText: "Which diagram shows the correct magnetic field?",
        explanation: "Field lines leave the north pole.",
        imageUrl: null,
        difficulty: QuestionDifficulty.Medium,
        year: 2019,
        source: "Jamb Series Remix - Past Questions and Answers on Physics",
        examReference: "2019:Q12",
        hasDiagram: true,
        diagramDescription: "A bar magnet with field lines.",
        options:
        [
            new QuestionOption("A", "Diagram A", true),
            new QuestionOption("B", "Diagram B", false)
        ]);
}
