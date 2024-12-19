using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Graph;

public record HardEdge(string SourceId, string TargetId) : EdgeDefinition(SourceId, TargetId, EdgeType.HardEdge);

public record ConditionalEdge(string SourceId, Func<IState, string> Router) : EdgeDefinition(SourceId, string.Empty, EdgeType.ConditionalEdge)
{
    public string EvaluateTarget(IState state) => Router(state);
}

public abstract record EdgeDefinition(string SourceId, string TargetId, EdgeType Type);