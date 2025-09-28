namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents the type of edge in the DAG.
/// </summary>
public enum EdgeType
{
    /// <summary>
    /// A hard edge that always executes the target node.
    /// </summary>
    HardEdge,

    /// <summary>
    /// A conditional edge that evaluates a condition to decide whether to execute the target node.
    /// </summary>
    ConditionalEdge
}

/// <summary>
/// Represents an edge between two nodes in the DAG.
/// </summary>
public interface IEdge
{
    /// <summary>
    /// Gets the source node identifier.
    /// </summary>
    string SourceId { get; }

    /// <summary>
    /// Gets the target node identifier.
    /// </summary>
    string TargetId { get; }

    /// <summary>
    /// Gets the type of the edge.
    /// </summary>
    EdgeType Type { get; }
}

/// <summary>
/// Represents a conditional edge that uses a router function to determine the next node.
/// </summary>
public interface IConditionalEdge : IEdge
{
    /// <summary>
    /// Gets all possible target node IDs this edge can route to.
    /// </summary>
    IReadOnlyList<string> PossibleTargets { get; }

    /// <summary>
    /// Evaluates the router function to determine the target node ID.
    /// </summary>
    /// <param name="state">The current workflow state.</param>
    /// <returns>The target node ID.</returns>
    string EvaluateTarget(IState state);
}