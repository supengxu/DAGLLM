using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Nodes;

public sealed class RagSearchNode : INode
{
    private readonly IRagService _ragService;
    private readonly int _topK;

    public string Id { get; }
    public string Name { get; }

    public RagSearchNode(string id, string name, IRagService ragService, int topK = 5)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _ragService = ragService ?? throw new ArgumentNullException(nameof(ragService));
        _topK = topK;
    }

    public async Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var workflowState = state as WorkflowState
                ?? throw new ArgumentException("Expected WorkflowState", nameof(state));

            var query = workflowState.Input ?? string.Empty;
            var results = await _ragService.SearchAsync(query, _topK, cancellationToken);

            var output = new Dictionary<string, object?>
            {
                ["rag_results"] = results.Select(r => new Dictionary<string, object?>
                {
                    ["content"] = r.Content,
                    ["source"] = r.Source,
                    ["score"] = r.Score,
                    ["chunk_index"] = r.ChunkIndex
                }).ToList(),
                ["rag_sources"] = results.Select(r => r.Source).Distinct().ToList()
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