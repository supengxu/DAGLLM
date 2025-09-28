using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.State;

public sealed class WorkflowState : IState
{
    public string? Input { get; set; }
    public IReadOnlyList<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    public Dictionary<string, object> Context { get; set; } = new();
    public WorkflowStatus Status { get; set; } = WorkflowStatus.NotStarted;
    public string? Error { get; set; }

    object? IState.Input { get => Input; set => Input = value?.ToString(); }
    IReadOnlyList<object> IState.Messages
    {
        get => Messages.Cast<object>().ToList();
        set => Messages = value.Select(m => m is ChatMessage cm ? cm : new ChatMessage(ChatRole.User, m?.ToString() ?? "")).ToList();
    }
    IDictionary<string, object> IState.Context => Context;
    WorkflowStatus IState.Status { get => Status; set => Status = value; }
    Exception? IState.Error
    {
        get => string.IsNullOrEmpty(Error) ? null : new Exception(Error);
        set => Error = value?.Message;
    }

    public static WorkflowState Initial => new();

    public WorkflowState WithInput(string? input)
    {
        return new WorkflowState { Input = input, Messages = Messages, Context = Context, Status = Status, Error = Error };
    }

    public WorkflowState WithMessages(IReadOnlyList<ChatMessage> messages)
    {
        return new WorkflowState { Input = Input, Messages = messages, Context = Context, Status = Status, Error = Error };
    }

    public WorkflowState WithContext(Dictionary<string, object> context)
    {
        return new WorkflowState { Input = Input, Messages = Messages, Context = context, Status = Status, Error = Error };
    }

    public WorkflowState WithStatus(WorkflowStatus status)
    {
        return new WorkflowState { Input = Input, Messages = Messages, Context = Context, Status = status, Error = Error };
    }

    public WorkflowState WithError(string? error)
    {
        return new WorkflowState { Input = Input, Messages = Messages, Context = Context, Status = Status, Error = error };
    }

    public WorkflowState AppendMessage(ChatMessage message)
    {
        var newMessages = new List<ChatMessage>(Messages) { message };
        return WithMessages(newMessages);
    }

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

public sealed record ChatMessage(
    ChatRole Role,
    string Content
);

public enum ChatRole
{
    System,
    User,
    Assistant,
    Tool
}
