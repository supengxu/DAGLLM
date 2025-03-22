namespace DAGLLM.Core.Services;

public sealed record WebSearchResult(
    string Title,
    string Url,
    string Snippet,
    string? Source = null
);

public interface IWebSearchService
{
    Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int maxResults = 10, CancellationToken cancellationToken = default);
}