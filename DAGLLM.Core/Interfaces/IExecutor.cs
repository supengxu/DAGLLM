namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents an executor that runs the DAG workflow.
/// </summary>
public interface IExecutor
{
    /// <summary>
    /// Executes the workflow with the given graph and initial state.
    /// </summary>
    /// <param name="graph">The workflow graph to execute.</param>
    /// <param name="state">The initial state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The final state after execution completes.</returns>
    Task<IState> ExecuteAsync(IGraph graph, IState state, CancellationToken cancellationToken = default);
}