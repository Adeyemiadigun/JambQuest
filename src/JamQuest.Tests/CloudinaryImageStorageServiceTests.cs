using System.Net;
using System.Text;
using FluentAssertions;
using JamQuest.Infrastructure.Options;
using JamQuest.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JamQuest.Tests;

public class CloudinaryImageStorageServiceTests
{
    [Fact]
    public async Task UploadImageAsync_SignsRequestAndReturnsSecureUrl()
    {
        var handler = new RecordingHandler(
            """
            {
              "secure_url": "https://res.cloudinary.com/demo/image/upload/v1700000000/jamquest/questions/42.png",
              "public_id": "jamquest/questions/42"
            }
            """);

        var options = Options.Create(new CloudinaryOptions
        {
            CloudName = "demo",
            ApiKey = "key-123",
            ApiSecret = "secret-456",
            Folder = "jamquest/questions"
        });

        var service = new CloudinaryImageStorageService(
            new HttpClient(handler),
            options,
            NullLogger<CloudinaryImageStorageService>.Instance);

        using var stream = new MemoryStream([1, 2, 3, 4]);

        var stored = await service.UploadImageAsync(stream, "diagram.png", "image/png", "42");

        stored.Url.Should().Be("https://res.cloudinary.com/demo/image/upload/v1700000000/jamquest/questions/42.png");
        stored.PublicId.Should().Be("jamquest/questions/42");

        handler.Fields.Should().ContainKey("api_key").WhoseValue.Should().Be("key-123");
        handler.Fields["public_id"].Should().Be("jamquest/questions/42");
        handler.Fields["overwrite"].Should().Be("true");
        handler.Fields["invalidate"].Should().Be("true");

        var expectedSignature = CloudinaryImageStorageService.ComputeSignature(
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["invalidate"] = "true",
                ["overwrite"] = "true",
                ["public_id"] = "jamquest/questions/42",
                ["timestamp"] = handler.Fields["timestamp"]
            },
            "secret-456");

        handler.Fields["signature"].Should().Be(expectedSignature);

        handler.RequestUri!.ToString().Should().Be("https://api.cloudinary.com/v1_1/demo/image/upload");
        handler.FileContentType.Should().Be("image/png");
        handler.FileBytes.Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public async Task UploadImageAsync_ThrowsWhenNotConfigured()
    {
        var service = new CloudinaryImageStorageService(
            new HttpClient(new RecordingHandler("{}")),
            Options.Create(new CloudinaryOptions()),
            NullLogger<CloudinaryImageStorageService>.Instance);

        using var stream = new MemoryStream([1]);

        var act = () => service.UploadImageAsync(stream, "diagram.png", "image/png", "1");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cloudinary is not configured*");
    }

    [Fact]
    public async Task UploadImageAsync_ThrowsWhenStorageRejectsUpload()
    {
        var handler = new RecordingHandler("""{"error":{"message":"Invalid Signature"}}""", HttpStatusCode.BadRequest);

        var service = new CloudinaryImageStorageService(
            new HttpClient(handler),
            Options.Create(new CloudinaryOptions
            {
                CloudName = "demo",
                ApiKey = "key",
                ApiSecret = "secret"
            }),
            NullLogger<CloudinaryImageStorageService>.Instance);

        using var stream = new MemoryStream([1]);

        var act = () => service.UploadImageAsync(stream, "diagram.png", "image/png", "1");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*400*");
    }

    [Fact]
    public void ComputeSignature_SortsParametersAndAppendsSecret()
    {
        var signature = CloudinaryImageStorageService.ComputeSignature(
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["timestamp"] = "1700000000",
                ["public_id"] = "jamquest/questions/42",
                ["overwrite"] = "true"
            },
            "secret");

        // sha1("overwrite=true&public_id=jamquest/questions/42&timestamp=1700000000secret")
        signature.Should().Be("308b42a3693da96565a4cb87cf77d686e1ca53d3");
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string _responseBody;
        private readonly HttpStatusCode _statusCode;

        public RecordingHandler(string responseBody, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _responseBody = responseBody;
            _statusCode = statusCode;
        }

        public Dictionary<string, string> Fields { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? FileContentType { get; private set; }
        public byte[]? FileBytes { get; private set; }
        public Uri? RequestUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;

            if (request.Content is MultipartFormDataContent form)
            {
                foreach (var part in form)
                {
                    var name = part.Headers.ContentDisposition?.Name?.Trim('"');
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    if (part.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        FileContentType = part.Headers.ContentType.MediaType;
                        FileBytes = await part.ReadAsByteArrayAsync(cancellationToken);
                    }
                    else
                    {
                        Fields[name] = (await part.ReadAsStringAsync(cancellationToken)).Trim('"');
                    }
                }
            }

            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
