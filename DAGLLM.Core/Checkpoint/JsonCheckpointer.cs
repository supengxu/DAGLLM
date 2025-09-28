using System.Text.Json;
using System.Text.Json.Serialization;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Checkpoint;

/// <summary>
/// A file-based JSON checkpointer that persists workflow state to disk.
/// </summary>
public sealed class JsonCheckpointer : ICheckpointer
{
    private readonly string _checkpointsDirectory;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Creates a new JsonCheckpointer.
    /// </summary>
    /// <param name="checkpointsDirectory">The base directory for storing checkpoints.</param>
    public JsonCheckpointer(string checkpointsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointsDirectory);
        _checkpointsDirectory = Path.GetFullPath(checkpointsDirectory);
    }

    /// <inheritdoc />
    public async Task SaveAsync(string workflowId, IState state, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowId);
        ArgumentNullException.ThrowIfNull(state);

        var workflowDir = GetWorkflowDirectory(workflowId);
        Directory.CreateDirectory(workflowDir);

        var filePath = Path.Combine(workflowDir, "latest.json");

        var dto = StateToDto(state);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var json = JsonSerializer.Serialize(dto, JsonOptions);
            await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IState?> LoadAsync(string workflowId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowId);

        var filePath = Path.Combine(GetWorkflowDirectory(workflowId), "latest.json");

        if (!File.Exists(filePath))
        {
            return null;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var json = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
            var dto = JsonSerializer.Deserialize<WorkflowStateDto>(json, JsonOptions);
            return dto is null ? null : DtoToState(dto);
        }
        catch (JsonException)
        {
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string workflowId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowId);

        var workflowDir = GetWorkflowDirectory(workflowId);

        if (!Directory.Exists(workflowDir))
        {
            return;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.Delete(workflowDir, recursive: true);
        }
        finally
        {
            _lock.Release();
        }
    }

    private string GetWorkflowDirectory(string workflowId)
    {
        // Sanitize workflowId to prevent directory traversal
        var invalidChars = Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\' }).ToArray();
        var safeId = string.Join("_", workflowId.Split(invalidChars));
        return Path.Combine(_checkpointsDirectory, safeId);
    }

    private static WorkflowStateDto StateToDto(IState state)
    {
        var messages = state.Messages?.Select(m => m is ChatMessage cm 
            ? new ChatMessageDto(cm.Role.ToString(), cm.Content) 
            : new ChatMessageDto("User", m?.ToString() ?? "")).ToList() ?? new List<ChatMessageDto>();

        var context = state.Context?.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value!) ?? new Dictionary<string, object>();

        return new WorkflowStateDto
        {
            Input = state.Input?.ToString(),
            Messages = messages,
            Context = context,
            Status = state.Status.ToString(),
            Error = state.Error?.Message
        };
    }

    private static WorkflowState DtoToState(WorkflowStateDto dto)
    {
        var messages = dto.Messages?.Select(m => new ChatMessage(
            Enum.TryParse<ChatRole>(m.Role ?? "User", out var role) ? role : ChatRole.User,
            m.Content ?? ""
        )).ToList() ?? new List<ChatMessage>();

        var context = dto.Context ?? new Dictionary<string, object>();
        var convertedContext = new Dictionary<string, object>();
        foreach (var kvp in context)
        {
            convertedContext[kvp.Key] = ConvertJsonElement(kvp.Value);
        }

        var status = Enum.TryParse<WorkflowStatus>(dto.Status, out var ws) 
            ? ws 
            : WorkflowStatus.NotStarted;

        return new WorkflowState
        {
            Input = dto.Input,
            Messages = messages,
            Context = convertedContext,
            Status = status,
            Error = dto.Error
        };
    }

    private static object ConvertJsonElement(object? value)
    {
        if (value is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.String => je.GetString() ?? "",
                JsonValueKind.Number => je.TryGetInt32(out var i) ? i : je.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null!,
                _ => je.ToString()
            };
        }
        return value ?? new object();
    }
}

/// <summary>
/// DTO for serializing workflow state to JSON.
/// </summary>
internal sealed record WorkflowStateDto
{
    [JsonPropertyName("input")]
    public string? Input { get; init; }

    [JsonPropertyName("messages")]
    public List<ChatMessageDto>? Messages { get; init; }

    [JsonPropertyName("context")]
    public Dictionary<string, object>? Context { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

/// <summary>
/// DTO for serializing chat messages.
/// </summary>
internal sealed record ChatMessageDto
{
    [JsonPropertyName("role")]
    public string? Role { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    public ChatMessageDto() { }

    public ChatMessageDto(string role, string content)
    {
        Role = role;
        Content = content;
    }
}