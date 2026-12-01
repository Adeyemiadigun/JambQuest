namespace JamQuest.Application.Interfaces;

public record StoredImage(string Url, string PublicId);

public interface IImageStorageService
{
    /// <summary>
    /// Uploads an image to remote storage. Reusing the same <paramref name="publicId"/>
    /// replaces the previous asset instead of creating a duplicate.
    /// </summary>
    Task<StoredImage> UploadImageAsync(
        Stream content,
        string fileName,
        string contentType,
        string publicId,
        CancellationToken ct = default);
}
