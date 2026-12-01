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

        ValidateImageType(command.FileName, command.ContentType);

        var bytes = await ReadBoundedBytesAsync(command.ImageStream, MaxImageBytes, ct);
        if (bytes.Length == 0)
            throw new BusinessRuleViolationException("EmptyImage", "The uploaded image is empty.");

        var detectedContentType = DetectImageContentType(bytes)
            ?? throw new BusinessRuleViolationException(
                "InvalidImageSignature",
                "The uploaded file does not match a valid PNG, JPEG, WEBP, or GIF image signature.");

        var question = await _questionRepository.GetByIdAsync(command.QuestionId, ct);
        if (question is null)
            throw new EntityNotFoundException("Question", command.QuestionId);

        await using var validatedStream = new MemoryStream(bytes, writable: false);
        var stored = await _imageStorage.UploadImageAsync(
            validatedStream,
            command.FileName,
            detectedContentType,
            command.QuestionId.ToString(),
            ct);

        question.AttachImage(stored.Url);
        await _unitOfWork.CommitAsync(ct);

        return stored.Url;
    }

    private static async Task<byte[]> ReadBoundedBytesAsync(Stream stream, long maxBytes, CancellationToken ct)
    {
        if (stream.CanSeek && stream.Length > maxBytes)
        {
            throw new BusinessRuleViolationException(
                "ImageTooLarge",
                $"Question images must be {maxBytes / (1024 * 1024)} MB or smaller.");
        }

        using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        long totalRead = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct);
            if (read == 0) break;

            totalRead += read;
            if (totalRead > maxBytes)
            {
                throw new BusinessRuleViolationException(
                    "ImageTooLarge",
                    $"Question images must be {maxBytes / (1024 * 1024)} MB or smaller.");
            }

            ms.Write(buffer, 0, read);
        }

        return ms.ToArray();
    }

    private static string? DetectImageContentType(ReadOnlySpan<byte> data)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data.Length >= 8 &&
            data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
            data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "image/png";
        }

        // JPEG: FF D8 FF
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return "image/jpeg";

        // GIF87a / GIF89a
        if (data.Length >= 6 &&
            data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x38 &&
            (data[4] == 0x37 || data[4] == 0x39) && data[5] == 0x61)
        {
            return "image/gif";
        }

        // WEBP: RIFF....WEBP
        if (data.Length >= 12 &&
            data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46 &&
            data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
        {
            return "image/webp";
        }

        return null;
    }

    private static void ValidateImageType(string? fileName, string? contentType)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new BusinessRuleViolationException(
                "UnsupportedImageType",
                "Only PNG, JPEG, WEBP, and GIF images are supported.");
        }

        if (!string.IsNullOrWhiteSpace(contentType) &&
            !AllowedContentTypes.Contains(contentType))
        {
            throw new BusinessRuleViolationException(
                "UnsupportedImageType",
                "Only PNG, JPEG, WEBP, and GIF images are supported.");
        }
    }
}
