namespace DAGLLM.Core.Interfaces;

/// <summary>
/// Represents a workflow event emitted during execution.
/// </summary>
public interface IWorkflowEvent
{
    /// <summary>
    /// Gets the event type.
    /// </summary>
    string EventType { get; }

    /// <summary>
    /// Gets the node identifier associated with the event (if applicable).
    /// </summary>
    string? NodeId { get; }

    /// <summary>
    /// Gets the timestamp of the event.
    /// </summary>
    DateTime Timestamp { get; }

    /// <summary>
    /// Gets the event data.
    /// </summary>
    IDictionary<string, object> Data { get; }
}

/// <summary>
/// Represents an event stream for workflow execution events.
/// </summary>
public interface IEventStream
{
    /// <summary>
    /// Emits a workflow event asynchronously.
    /// </summary>
    /// <param name="workflowEvent">The event to emit.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task EmitAsync(IWorkflowEvent workflowEvent, CancellationToken cancellationToken = default);
}