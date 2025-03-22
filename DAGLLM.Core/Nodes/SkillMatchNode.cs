using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Nodes;

public sealed class SkillMatchNode : INode
{
    private readonly ISkillRegistry _registry;

    public string Id { get; }
    public string Name { get; }

    public SkillMatchNode(string id, string name, ISkillRegistry registry)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public async Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var workflowState = state as WorkflowState
                ?? throw new ArgumentException("Expected WorkflowState", nameof(state));

            var query = workflowState.Input ?? string.Empty;
            var matches = await _registry.MatchSkillsAsync(query, cancellationToken);

            var topMatch = matches.FirstOrDefault();
            var output = new Dictionary<string, object?>
            {
                ["matched_skill"] = topMatch?.SkillId ?? string.Empty,
                ["all_matches"] = matches.Select(m => new Dictionary<string, object?>
                {
                    ["skill_id"] = m.SkillId,
                    ["skill_name"] = m.SkillName,
                    ["score"] = m.Score,
                    ["description"] = m.Description
                }).ToList()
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