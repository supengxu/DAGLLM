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

public class WebSearchNodeTests
{
    [Fact]
    public async Task ExecuteAsync_WithQuery_ReturnsSearchResults()
    {
        var mockService = new Mock<IWebSearchService>();
        var results = new List<WebSearchResult>
        {
            new("Result 1", "https://example.com/1", "Snippet 1"),
            new("Result 2", "https://example.com/2", "Snippet 2")
        };

        mockService
            .Setup(s => s.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(results);

        var node = new WebSearchNode("web-search-1", "Web Search", mockService.Object, 10);
        var state = WorkflowState.Initial.WithInput("Search query");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.NotNull(outputDict["web_search_results"]);
        var resultsText = outputDict["web_search_results"] as string;
        Assert.Contains("Result 1", resultsText);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoResults_ReturnsEmptyResults()
    {
        var mockService = new Mock<IWebSearchService>();
        mockService
            .Setup(s => s.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<WebSearchResult>());

        var node = new WebSearchNode("web-search-2", "Web Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("No results query");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_ReturnsCancelledResult()
    {
        var mockService = new Mock<IWebSearchService>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var node = new WebSearchNode("web-search-3", "Web Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("Query");

        var result = await node.ExecuteAsync(state, cts.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal("Execution cancelled", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithException_ReturnsErrorResult()
    {
        var mockService = new Mock<IWebSearchService>();
        mockService
            .Setup(s => s.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Throws(new System.InvalidOperationException("Search API error"));

        var node = new WebSearchNode("web-search-4", "Web Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("Query");

        var result = await node.ExecuteAsync(state);

        Assert.False(result.IsSuccess);
        Assert.Equal("Search API error", result.ErrorMessage);
    }
}