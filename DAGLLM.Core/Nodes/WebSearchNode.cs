using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Nodes;

public sealed class WebSearchNode : INode
{
    private readonly IWebSearchService _searchService;
    private readonly int _maxResults;

    public string Id { get; }
    public string Name { get; }

    public WebSearchNode(string id, string name, IWebSearchService searchService, int maxResults = 10)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _searchService = searchService ?? throw new ArgumentNullException(nameof(searchService));
        _maxResults = maxResults;
    }

    public async Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var workflowState = state as WorkflowState
                ?? throw new ArgumentException("Expected WorkflowState", nameof(state));

            var query = workflowState.Input ?? string.Empty;
            var results = await _searchService.SearchAsync(query, _maxResults, cancellationToken);

            var formattedResults = string.Join("\n\n", results.Select(r => 
                $"Title: {r.Title}\nUrl: {r.Url}\nSnippet: {r.Snippet}"));

            var output = new Dictionary<string, object?>
            {
                ["web_search_results"] = formattedResults
            };

            return new NodeResult(output);
        }
        catch (OperationCanceledException)
        {
            return new NodeResult(null, false, "Execution cancelled");
        }
        catch (Exception ex)
        {
            return new NodeResult(null, false, ex.Message);
        }
    }

    private sealed class NodeResult : INodeResult
    {
        public object? Output { get; }
        public bool IsSuccess { get; }
        public string? ErrorMessage { get; }

        public NodeResult(object? output, bool isSuccess = true, string? errorMessage = null)
        {
            Output = output;
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
        }
    }
}