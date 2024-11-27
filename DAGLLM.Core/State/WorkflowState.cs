using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.State;

public sealed record WorkflowState(
    string? Input,
    IReadOnlyList<ChatMessage> Messages,
    Dictionary<string, object> Context,
    WorkflowStatus Status,
    string? Error
) : IState
{
    object? IState.Input { get => Input; set => throw new NotSupportedException("Use WithInput method for immutable updates"); }
    IReadOnlyList<object> IState.Messages { get => Messages; set => throw new NotSupportedException("Use WithMessages or AppendMessage method for immutable updates"); }
    IDictionary<string, object> IState.Context => Context;
    WorkflowStatus IState.Status { get => Status; set => throw new NotSupportedException("Use WithStatus method for immutable updates"); }
    Exception? IState.Error { get => string.IsNullOrEmpty(Error) ? null : new Exception(Error); set => throw new NotSupportedException("Use WithError method for immutable updates"); }

    /// <summary>
    /// Creates a new workflow state with initial values.
    /// </summary>
    public static WorkflowState Initial => new(
        Input: null,
        Messages: new List<ChatMessage>(),
        Context: new Dictionary<string, object>(),
        Status: WorkflowStatus.NotStarted,
        Error: null
    );

    /// <summary>
    /// Creates a copy with updated Input.
    /// </summary>
    public WorkflowState WithInput(string? input) => this with { Input = input };

    /// <summary>
    /// Creates a copy with updated Messages.
    /// </summary>
    public WorkflowState WithMessages(IReadOnlyList<ChatMessage> messages) => this with { Messages = messages };

    /// <summary>
    /// Creates a copy with updated Context.
    /// </summary>
    public WorkflowState WithContext(Dictionary<string, object> context) => this with { Context = context };

    /// <summary>
    /// Creates a copy with updated Status.
    /// </summary>
    public WorkflowState WithStatus(WorkflowStatus status) => this with { Status = status };

    /// <summary>
    /// Creates a copy with updated Error.
    /// </summary>
    public WorkflowState WithError(string? error) => this with { Error = error };

    /// <summary>
    /// Creates a copy with updated Messages (append operation).
    /// </summary>
    public WorkflowState AppendMessage(ChatMessage message)
    {
        var newMessages = new List<ChatMessage>(Messages) { message };
        return WithMessages(newMessages);
    }

    /// <summary>
    /// Creates a copy with updated Context (merge operation).
    /// </summary>
    public WorkflowState MergeContext(IDictionary<string, object> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        
        var newContext = new Dictionary<string, object>(Context);
        foreach (var kvp in updates)
        {
            newContext[kvp.Key] = kvp.Value;
        }
        return WithContext(newContext);
    }

    /// <summary>
    /// Applies node outputs to this state using the provided reducer registry.
    /// </summary>
    public WorkflowState Apply(IDictionary<string, object?> outputs, StateReducerRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(outputs);
        ArgumentNullException.ThrowIfNull(registry);
        
        var current = this;

        foreach (var (fieldName, newValue) in outputs)
        {
            if (newValue is null) continue;

            var reducedValue = fieldName switch
            {
                nameof(Input) => registry.Reduce(fieldName, current.Input, newValue),
                nameof(Messages) => registry.Reduce<IReadOnlyList<ChatMessage>>(fieldName, current.Messages, newValue),
                nameof(Context) => registry.Reduce<Dictionary<string, object>>(fieldName, current.Context, newValue),
                nameof(Status) => registry.Reduce<WorkflowStatus>(fieldName, current.Status, newValue),
                nameof(Error) => registry.Reduce<string?>(fieldName, current.Error, newValue),
                _ => newValue
            };

            current = fieldName switch
            {
                nameof(Input) => current.WithInput(reducedValue as string),
                nameof(Messages) => current.WithMessages(reducedValue as IReadOnlyList<ChatMessage> ?? current.Messages),
                nameof(Context) => current.WithContext(reducedValue as Dictionary<string, object> ?? current.Context),
                nameof(Status) => current.WithStatus(reducedValue is WorkflowStatus s ? s : current.Status),
                nameof(Error) => current.WithError(reducedValue as string),
                _ => current
            };
        }

        return current;
    }
}

/// <summary>
/// Represents a chat message with role and content.
/// </summary>
public sealed record ChatMessage(
    ChatRole Role,
    string Content
);

/// <summary>
/// Represents the role of a chat message.
/// </summary>
public enum ChatRole
{
    System,
    User,
    Assistant,
    Tool
}