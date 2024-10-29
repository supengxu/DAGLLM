namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents a directed acyclic graph (DAG) workflow.
/// </summary>
public interface IGraph
{
    /// <summary>
    /// Gets the collection of nodes in the graph.
    /// </summary>
    IReadOnlyCollection<INode> Nodes { get; }

    /// <summary>
    /// Gets the collection of edges in the graph.
    /// </summary>
    IReadOnlyCollection<IEdge> Edges { get; }

    /// <summary>
    /// Gets the entry node of the graph.
    /// </summary>
    INode? EntryNode { get; }
}