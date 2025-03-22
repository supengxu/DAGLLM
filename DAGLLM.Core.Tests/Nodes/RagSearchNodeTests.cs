using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;
using Moq;
using StateChatMessage = DAGLLM.Core.State.ChatMessage;
using StateChatRole = DAGLLM.Core.State.ChatRole;

namespace DAGLLM.Core.Tests.Nodes;

public class RagSearchNodeTests
{
    [Fact]
    public async Task ExecuteAsync_WithQuery_ReturnsRagResults()
    {
        var mockService = new Mock<IRagService>();
        var results = new List<RagResult>
        {
            new("RAG content 1", "doc-1", 0.92, 1),
            new("RAG content 2", "doc-2", 0.88, 2)
        };

        mockService
            .Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(results);

        var node = new RagSearchNode("rag-1", "RAG Search", mockService.Object, 5);
        var state = WorkflowState.Initial.WithInput("What is RAG?");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.NotNull(outputDict["rag_results"]);
        Assert.NotNull(outputDict["rag_sources"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoResults_ReturnsEmptyLists()
    {
        var mockService = new Mock<IRagService>();
        mockService
            .Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RagResult>());

        var node = new RagSearchNode("rag-2", "RAG Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("Unknown topic");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_ReturnsCancelledResult()
    {
        var mockService = new Mock<IRagService>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var node = new RagSearchNode("rag-3", "RAG Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("Query");

        var result = await node.ExecuteAsync(state, cts.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal("Execution cancelled", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithException_ReturnsErrorResult()
    {
        var mockService = new Mock<IRagService>();
        mockService
            .Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Throws(new System.InvalidOperationException("RAG service error"));

        var node = new RagSearchNode("rag-4", "RAG Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("Query");

        var result = await node.ExecuteAsync(state);

        Assert.False(result.IsSuccess);
        Assert.Equal("RAG service error", result.ErrorMessage);
    }
}