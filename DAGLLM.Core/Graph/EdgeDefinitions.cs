using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Graph;

public record HardEdge(string SourceId, string TargetId) : EdgeDefinition(SourceId, TargetId, EdgeType.HardEdge);

public record ConditionalEdge : EdgeDefinition
{
    public Func<IState, string> Router { get; }
    public IReadOnlyList<string> PossibleTargets { get; }

    public ConditionalEdge(string sourceId, Func<IState, string> router, IReadOnlyList<string> possibleTargets)
        : base(sourceId, string.Empty, EdgeType.ConditionalEdge)
    {
        Router = router ?? throw new ArgumentNullException(nameof(router));
        PossibleTargets = possibleTargets ?? throw new ArgumentNullException(nameof(possibleTargets));
        
        if (possibleTargets.Count == 0)
            throw new ArgumentException("At least one possible target must be specified", nameof(possibleTargets));
    }

    public string EvaluateTarget(IState state) => Router(state);
}

public abstract record EdgeDefinition(string SourceId, string TargetId, EdgeType Type);
