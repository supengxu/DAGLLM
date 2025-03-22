using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Nodes;

public sealed class FallbackNode : INode
{
    private readonly string _fallbackMessage;

    public string Id { get; }
    public string Name { get; }

    public FallbackNode(string id, string name, string? fallbackMessage = null)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _fallbackMessage = fallbackMessage ?? "I'm sorry, I couldn't find a suitable response to your query. Please try rephrasing your question or providing more context.";
    }

    public Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        var output = new Dictionary<string, object?>
        {
            ["final_response"] = _fallbackMessage
        };

        return Task.FromResult<INodeResult>(new NodeResult(output));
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