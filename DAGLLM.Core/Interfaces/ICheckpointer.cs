namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents a checkpointer that saves and loads workflow state.
/// </summary>
public interface ICheckpointer
{
    /// <summary>
    /// Saves the workflow state asynchronously.
    /// </summary>
    /// <param name="workflowId">The unique identifier of the workflow.</param>
    /// <param name="state">The state to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SaveAsync(string workflowId, IState state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the workflow state asynchronously.
    /// </summary>
    /// <param name="workflowId">The unique identifier of the workflow.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The loaded state, or null if not found.</returns>
    Task<IState?> LoadAsync(string workflowId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the workflow state asynchronously.
    /// </summary>
    /// <param name="workflowId">The unique identifier of the workflow.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task DeleteAsync(string workflowId, CancellationToken cancellationToken = default);
}