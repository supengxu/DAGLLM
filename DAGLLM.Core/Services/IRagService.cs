namespace DAGLLM.Core.Services;

public sealed record RagResult(
    string Content,
    string Source,
    double Score,
    int? ChunkIndex = null
);

public interface IRagService
{
    Task<IReadOnlyList<RagResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default);
}