namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents the result of a node execution.
/// </summary>
public interface INodeResult
{
    /// <summary>
    /// Gets the output data from the node execution.
    /// </summary>
    object? Output { get; }

    /// <summary>
    /// Gets a value indicating whether the execution was successful.
    /// </summary>
    bool IsSuccess { get; }

    /// <summary>
    /// Gets any error message if the execution failed.
    /// </summary>
    string? ErrorMessage { get; }
}

/// <summary>
/// Represents a node in the DAG workflow.
/// </summary>
public interface INode
{
    /// <summary>
    /// Gets the unique identifier of the node.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Gets the display name of the node.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Executes the node with the given state.
    /// </summary>
    /// <param name="state">The current workflow state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the node execution.</returns>
    Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default);
}