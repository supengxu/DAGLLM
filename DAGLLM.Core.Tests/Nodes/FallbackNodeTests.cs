using System.Threading;
using System.Threading.Tasks;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Tests.Nodes;

public class FallbackNodeTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsDefaultFallbackMessage()
    {
        var node = new FallbackNode("fallback-1", "Fallback");
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.Equal("I'm sorry, I couldn't find a suitable response to your query. Please try rephrasing your question or providing more context.", outputDict["final_response"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithCustomMessage_ReturnsCustomMessage()
    {
        var customMessage = "Custom fallback response";
        var node = new FallbackNode("fallback-2", "Fallback", customMessage);
        var state = WorkflowState.Initial;

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.Equal(customMessage, outputDict["final_response"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithState_IgnoresStateAndReturnsFallback()
    {
        var node = new FallbackNode("fallback-3", "Fallback", "Fixed response");
        var state = WorkflowState.Initial.WithInput("Some input");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.Equal("Fixed response", outputDict["final_response"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_StillSucceeds()
    {
        var node = new FallbackNode("fallback-4", "Fallback");
        var state = WorkflowState.Initial;
        using var cts = new CancellationTokenSource();

        var result = await node.ExecuteAsync(state, cts.Token);

        Assert.True(result.IsSuccess);
    }
}