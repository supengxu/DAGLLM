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