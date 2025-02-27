using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using CodeAgentDemo.Models;
using CodeAgentDemo.Providers;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.State;
using Moq;
using StateChatMessage = DAGLLM.Core.State.ChatMessage;
using StateChatRole = DAGLLM.Core.State.ChatRole;

namespace DAGLLM.Core.Tests.Nodes;

public class LlmNodeTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidMessages_ReturnsAssistantMessage()
    {
        var mockProvider = new Mock<IChatProvider>();
        var config = new LlmNodeConfig
        {
            SystemPrompt = "You are a helpful assistant.",
            Model = "gpt-4",
            Temperature = 0.7
        };

        mockProvider
            .Setup(p => p.CompleteStreamingAsync(
                It.IsAny<IEnumerable<CodeAgentDemo.Models.ChatMessage>>(),
                It.IsAny<ChatOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns(GetEmptyAsyncChunk());

        var node = new LlmNode("llm-1", "LLM Node", mockProvider.Object, config);
        var state = WorkflowState.Initial.WithMessages(new List<StateChatMessage>
        {
            new(StateChatRole.User, "Hello!")
        });

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        Assert.True(result.Output is Dictionary<string, object?>);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.True(outputDict.ContainsKey("Messages"));
    }

    [Fact]
    public async Task ExecuteAsync_WithNoMessages_ReturnsAssistantMessage()
    {
        var mockProvider = new Mock<IChatProvider>();
        var config = new LlmNodeConfig
        {
            SystemPrompt = "You are a helpful assistant.",
            Temperature = 0.5
        };

        mockProvider
            .Setup(p => p.CompleteStreamingAsync(
                It.IsAny<IEnumerable<CodeAgentDemo.Models.ChatMessage>>(),
                It.IsAny<ChatOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns(GetEmptyAsyncChunk());

        var node = new LlmNode("llm-2", "LLM Node", mockProvider.Object, config);
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_ReturnsCancelledResult()
    {
        var mockProvider = new Mock<IChatProvider>();
        var config = new LlmNodeConfig();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var node = new LlmNode("llm-3", "LLM Node", mockProvider.Object, config);
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state, cts.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal("Execution cancelled", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithException_ReturnsErrorResult()
    {
        var mockProvider = new Mock<IChatProvider>();
        var config = new LlmNodeConfig();

        mockProvider
            .Setup(p => p.CompleteStreamingAsync(
                It.IsAny<IEnumerable<CodeAgentDemo.Models.ChatMessage>>(),
                It.IsAny<ChatOptions>(),
                It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("API error"));

        var node = new LlmNode("llm-4", "LLM Node", mockProvider.Object, config);
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state);

        Assert.False(result.IsSuccess);
        Assert.Equal("API error", result.ErrorMessage);
    }

    [Fact]
    public void LlmNodeConfig_DefaultValues_AreCorrect()
    {
        var config = new LlmNodeConfig();

        Assert.Null(config.SystemPrompt);
        Assert.Null(config.Model);
        Assert.Equal(0.7, config.Temperature);
        Assert.Equal(4096, config.MaxTokens);
    }

    [Fact]
    public void LlmNodeConfig_WithCustomValues_AreCorrect()
    {
        var config = new LlmNodeConfig
        {
            SystemPrompt = "Custom prompt",
            Model = "gpt-4o",
            Temperature = 0.9,
            MaxTokens = 8192
        };

        Assert.Equal("Custom prompt", config.SystemPrompt);
        Assert.Equal("gpt-4o", config.Model);
        Assert.Equal(0.9, config.Temperature);
        Assert.Equal(8192, config.MaxTokens);
    }

    [Fact]
    public async Task ExecuteAsync_EmitsStateUpdateEvents()
    {
        var mockProvider = new Mock<IChatProvider>();
        var mockEventStream = new Mock<IEventStream>();
        var config = new LlmNodeConfig { SystemPrompt = "Test" };

        var responseChunks = new List<StreamChunk>
        {
            new("Hello", null, null),
            new("World", null, null)
        };

        mockProvider
            .Setup(p => p.CompleteStreamingAsync(
                It.IsAny<IEnumerable<CodeAgentDemo.Models.ChatMessage>>(),
                It.IsAny<ChatOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns(ToAsyncEnumerable(responseChunks));

        mockEventStream
            .Setup(e => e.EmitAsync(It.IsAny<IWorkflowEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var node = new LlmNode("llm-5", "LLM Node", mockProvider.Object, config, mockEventStream.Object);
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state);

        mockEventStream.Verify(
            e => e.EmitAsync(It.IsAny<IWorkflowEvent>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    private static async IAsyncEnumerable<StreamChunk> GetEmptyAsyncChunk()
    {
        await Task.CompletedTask;
        yield break;
    }

    private static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(List<T> list)
    {
        foreach (var item in list)
        {
            yield return await Task.FromResult(item);
        }
    }
}