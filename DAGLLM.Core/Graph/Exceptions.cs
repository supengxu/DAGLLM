namespace DAGLLM.Core.Graph;

/// <summary>
/// Exception thrown when a cycle is detected in the graph.
/// </summary>
public class CycleDetectedException : Exception
{
    /// <summary>
    /// Gets the node ID that forms the cycle.
    /// </summary>
    public string NodeId { get; }

    /// <summary>
    /// Gets the path of nodes forming the cycle.
    /// </summary>
    public IReadOnlyList<string> CyclePath { get; }

    public CycleDetectedException(string nodeId, IEnumerable<string> cyclePath)
        : base($"Cycle detected involving node '{nodeId}'. Cycle path: {string.Join(" -> ", cyclePath)}")
    {
        NodeId = nodeId;
        CyclePath = cyclePath.ToList().AsReadOnly();
    }
}

/// <summary>
/// Exception thrown when the graph has no entry point defined.
/// </summary>
public class MissingEntryPointException : Exception
{
    public MissingEntryPointException()
        : base("Graph must have an entry point node defined. Call SetEntry() to specify the entry node.") { }
}

/// <summary>
/// Exception thrown when a node referenced in an edge is not found in the graph.
/// </summary>
public class NodeNotFoundException : Exception
{
    public string NodeId { get; }

    public NodeNotFoundException(string nodeId)
        : base($"Node with ID '{nodeId}' not found in the graph.") 
    {
        NodeId = nodeId;
    }
}

/// <summary>
/// Exception thrown when the graph has unreachable nodes.
/// </summary>
public class UnreachableNodesException : Exception
{
    public IReadOnlyList<string> UnreachableNodeIds { get; }

    public UnreachableNodesException(IEnumerable<string> unreachableNodeIds)
        : base($"Found unreachable nodes: {string.Join(", ", unreachableNodeIds)}")
    {
        UnreachableNodeIds = unreachableNodeIds.ToList().AsReadOnly();
    }
}