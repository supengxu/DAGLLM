using System.Runtime.CompilerServices;
using System.Text;
using CodeAgentDemo.Models;
using CodeAgentDemo.Providers;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using ChatMessage = CodeAgentDemo.Models.ChatMessage;
using ChatRole = CodeAgentDemo.Models.ChatRole;

namespace DAGLLM.Core.Nodes;

public sealed class LlmNode : INode
{
    private readonly IChatProvider _chatProvider;
    private readonly LlmNodeConfig _config;
    private readonly IEventStream? _eventStream;

    public string Id { get; }
    public string Name { get; }

    public LlmNode(
        string id,
        string name,
        IChatProvider chatProvider,
        LlmNodeConfig config,
        IEventStream? eventStream = null)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _chatProvider = chatProvider ?? throw new ArgumentNullException(nameof(chatProvider));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _eventStream = eventStream;
    }

    public async Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var workflowState = state as WorkflowState
                ?? throw new ArgumentException("Expected WorkflowState", nameof(state));

            var messages = BuildMessages(workflowState);

            var options = new ChatOptions
            {
                SystemPrompt = _config.SystemPrompt,
                MaxTokens = _config.MaxTokens
            };

            var responseBuilder = new StringBuilder();
            await foreach (var chunk in _chatProvider.CompleteStreamingAsync(messages, options, cancellationToken))
            {
                if (!string.IsNullOrEmpty(chunk.TextDelta))
                {
                    responseBuilder.Append(chunk.TextDelta);

                    await _eventStream?.EmitAsync(
                        WorkflowEvent.StateUpdate(Id, new Dictionary<string, object>
                        {
                            ["delta"] = chunk.TextDelta,
                            ["accumulated"] = responseBuilder.ToString()
                        }),
                        cancellationToken)!;
                }
            }

            var responseContent = responseBuilder.ToString();
            var assistantMessage = ChatMessage.CreateText(ChatRole.Assistant, responseContent);

            var output = new Dictionary<string, object?>
            {
                ["Messages"] = new List<ChatMessage> { assistantMessage }
            };

            return new NodeResult(output);
        }
        catch (OperationCanceledException)
        {
            return new NodeResult(null, false, "Execution cancelled");
        }
        catch (Exception ex)
        {
            return new NodeResult(null, false, ex.Message);
        }
    }

    private List<ChatMessage> BuildMessages(WorkflowState state)
    {
        var messages = new List<ChatMessage>();

        if (!string.IsNullOrEmpty(_config.SystemPrompt))
        {
            messages.Add(ChatMessage.CreateText(ChatRole.System, _config.SystemPrompt));
        }

        foreach (var msg in state.Messages)
        {
            messages.Add(ChatMessage.CreateText(
                ConvertRole(msg.Role),
                msg.Content));
        }

        return messages;
    }

    private static ChatRole ConvertRole(State.ChatRole role) => role switch
    {
        State.ChatRole.System => ChatRole.System,
        State.ChatRole.User => ChatRole.User,
        State.ChatRole.Assistant => ChatRole.Assistant,
        State.ChatRole.Tool => ChatRole.Tool,
        _ => ChatRole.User
    };

    private sealed class NodeResult : INodeResult
    {
        public object? Output { get; }
        public bool IsSuccess { get; }
        public string? ErrorMessage { get; }

        public NodeResult(object? output, bool isSuccess = true, string? errorMessage = null)
        {
            Output = output;
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
        }
    }
}