namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents the state of a workflow execution.
/// </summary>
public interface IState
{
    /// <summary>
    /// Gets or sets the input data for the workflow.
    /// </summary>
    object? Input { get; set; }

    /// <summary>
    /// Gets or sets the message history for the workflow.
    /// </summary>
    IReadOnlyList<object> Messages { get; set; }

    /// <summary>
    /// Gets or sets the execution context data.
    /// </summary>
    IDictionary<string, object> Context { get; }

    /// <summary>
    /// Gets or sets the current execution status.
    /// </summary>
    WorkflowStatus Status { get; set; }

    /// <summary>
    /// Gets or sets any error that occurred during execution.
    /// </summary>
    Exception? Error { get; set; }
}

/// <summary>
/// Represents the status of a workflow execution.
/// </summary>
public enum WorkflowStatus
{
    /// <summary>
    /// The workflow has not started.
    /// </summary>
    NotStarted,

    /// <summary>
    /// The workflow is currently running.
    /// </summary>
    Running,

    /// <summary>
    /// The workflow completed successfully.
    /// </summary>
    Completed,

    /// <summary>
    /// The workflow failed with an error.
    /// </summary>
    Failed,

    /// <summary>
    /// The workflow was cancelled.
    /// </summary>
    Cancelled
}