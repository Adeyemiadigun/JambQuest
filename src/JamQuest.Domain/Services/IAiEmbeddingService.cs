namespace JamQuest.Domain.Services;

public interface IAiEmbeddingService
{
    /// <summary>
    /// Generates an embedding vector for a single text.
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates embeddings for multiple texts in a batch.
    /// </summary>
    Task<Dictionary<int, float[]>> GenerateEmbeddingsBatchAsync(
        IEnumerable<(int id, string text)> items,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes cosine similarity between two embedding vectors.
    /// </summary>
    double CosineSimilarity(float[] a, float[] b);
}
