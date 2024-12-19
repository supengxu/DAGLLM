using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Graph;

/// <summary>
/// Represents a node definition in the graph builder.
/// </summary>
/// <param name="Id">The unique identifier of the node.</param>
/// <param name="Name">The display name of the node.</param>
/// <param name="Node">The node instance.</param>
public record NodeDefinition(string Id, string Name, INode Node);