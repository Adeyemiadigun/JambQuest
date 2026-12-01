namespace JamQuest.Application.Features.Questions.Commands;

public record AttachQuestionImageCommand(
    int QuestionId,
    Stream ImageStream,
    string FileName,
    string ContentType) : IRequest<string>;

public class AttachQuestionImageCommandHandler : IRequestHandler<AttachQuestionImageCommand, string>
{
    public const long MaxImageBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp",
        "image/gif"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".webp",
        ".gif"
    };

    private readonly IQuestionRepository _questionRepository;
    private readonly IImageStorageService _imageStorage;
    private readonly IUnitOfWork _unitOfWork;

    public AttachQuestionImageCommandHandler(
        IQuestionRepository questionRepository,
        IImageStorageService imageStorage,
        IUnitOfWork unitOfWork)
    {
        _questionRepository = questionRepository;
        _imageStorage = imageStorage;
        _unitOfWork = unitOfWork;
    }

    public async Task<string> Handle(AttachQuestionImageCommand command, CancellationToken ct)
    {
        if (command.ImageStream is null)
            throw new BusinessRuleViolationException("MissingImage", "An image file is required.");

        if (command.ImageStream.CanSeek && command.ImageStream.Length == 0)
            throw new BusinessRuleViolationException("EmptyImage", "The uploaded image is empty.");

        if (command.ImageStream.CanSeek && command.ImageStream.Length > MaxImageBytes)
            throw new BusinessRuleViolationException(
                "ImageTooLarge",
                $"Question images must be {MaxImageBytes / (1024 * 1024)} MB or smaller.");

        ValidateImageType(command.FileName, command.ContentType);

        var question = await _questionRepository.GetByIdAsync(command.QuestionId, ct);
        if (question is null)
            throw new EntityNotFoundException("Question", command.QuestionId);

        var stored = await _imageStorage.UploadImageAsync(
            command.ImageStream,
            command.FileName,
            NormalizeContentType(command.FileName, command.ContentType),
            command.QuestionId.ToString(),
            ct);

        question.AttachImage(stored.Url);
        await _unitOfWork.CommitAsync(ct);

        return stored.Url;
    }

    private static void ValidateImageType(string? fileName, string? contentType)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (!AllowedExtensions.Contains(extension))
            throw new BusinessRuleViolationException(
                "UnsupportedImageType",
                "Only PNG, JPEG, WEBP, and GIF images are supported.");

        if (!string.IsNullOrWhiteSpace(contentType) &&
            contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) &&
            !AllowedContentTypes.Contains(contentType))
        {
            throw new BusinessRuleViolationException(
                "UnsupportedImageType",
                "Only PNG, JPEG, WEBP, and GIF images are supported.");
        }

        if (!string.IsNullOrWhiteSpace(contentType) &&
            !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleViolationException(
                "UnsupportedImageType",
                "The uploaded file is not an image.");
        }
    }

    private static string NormalizeContentType(string? fileName, string? contentType)
    {
        if (!string.IsNullOrWhiteSpace(contentType) &&
            contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return contentType;
        }

        return Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };
    }
}
