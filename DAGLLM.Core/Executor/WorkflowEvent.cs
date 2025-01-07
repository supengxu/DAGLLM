using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Executor;

public sealed class WorkflowEvent : IWorkflowEvent
{
    public string EventType { get; }
    public string? NodeId { get; }
    public DateTime Timestamp { get; }
    public IDictionary<string, object> Data { get; }

    public WorkflowEvent(string eventType, string? nodeId = null, IDictionary<string, object>? data = null)
    {
        EventType = eventType ?? throw new ArgumentNullException(nameof(eventType));
        NodeId = nodeId;
        Timestamp = DateTime.UtcNow;
        Data = data ?? new Dictionary<string, object>();
    }

    public static WorkflowEvent NodeStart(string nodeId, string nodeName)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        ArgumentNullException.ThrowIfNull(nodeName);

        return new WorkflowEvent("node_start", nodeId, new Dictionary<string, object>
        {
            ["node_name"] = nodeName
        });
    }

    public static WorkflowEvent NodeComplete(string nodeId, string nodeName, INodeResult result)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        ArgumentNullException.ThrowIfNull(nodeName);
        ArgumentNullException.ThrowIfNull(result);

        return new WorkflowEvent("node_complete", nodeId, new Dictionary<string, object>
        {
            ["node_name"] = nodeName,
            ["success"] = result.IsSuccess,
            ["output"] = result.Output!,
            ["error"] = result.ErrorMessage!
        });
    }

    public static WorkflowEvent StateUpdate(string? nodeId = null, IDictionary<string, object>? data = null)
    {
        return new WorkflowEvent("state_update", nodeId, data);
    }

    public static WorkflowEvent Error(string? nodeId, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return new WorkflowEvent("error", nodeId, new Dictionary<string, object>
        {
            ["exception_type"] = exception.GetType().Name,
            ["message"] = exception.Message,
            ["stack_trace"] = exception.StackTrace!
        });
    }
}