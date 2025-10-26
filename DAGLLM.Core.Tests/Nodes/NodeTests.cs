using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Nodes;

public class FallbackNodeTests
{
    [Fact]
    public void Constructor_WithNullId_ShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new FallbackNode(null!, "Test"));
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new FallbackNode("id", null!));
    }

    [Fact]
    public async Task ExecuteAsync_ShouldReturnDefaultMessage()
    {
        // Arrange
        var node = new FallbackNode("fallback", "Fallback");
        var state = WorkflowState.Initial;

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Output.ShouldBeAssignableTo<IDictionary<string, object?>>();
        var output = (IDictionary<string, object?>)result.Output!;
        output.ShouldContainKey("final_response");
        output["final_response"]!.ToString()!.ShouldContain("couldn't find");
    }

    [Fact]
    public async Task ExecuteAsync_WithCustomMessage_ShouldReturnCustomMessage()
    {
        // Arrange
        var customMessage = "Custom fallback message";
        var node = new FallbackNode("fallback", "Fallback", customMessage);
        var state = WorkflowState.Initial;

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var output = (IDictionary<string, object?>)result.Output!;
        output["final_response"].ShouldBe(customMessage);
    }
}

public class LlmNodeConfigTests
{
    [Fact]
    public void DefaultValues_ShouldBeCorrect()
    {
        // Act
        var config = new LlmNodeConfig();

        // Assert
        config.SystemPrompt.ShouldBeNull();
        config.Model.ShouldBeNull();
        config.Temperature.ShouldBe(0.7);
        config.MaxTokens.ShouldBe(4096);
    }

    [Fact]
    public void WithValues_ShouldSetCorrectly()
    {
        // Act
        var config = new LlmNodeConfig
        {
            SystemPrompt = "You are helpful",
            Model = "gpt-4",
            Temperature = 0.5,
            MaxTokens = 2048
        };

        // Assert
        config.SystemPrompt.ShouldBe("You are helpful");
        config.Model.ShouldBe("gpt-4");
        config.Temperature.ShouldBe(0.5);
        config.MaxTokens.ShouldBe(2048);
    }
}

public class SkillMatchNodeTests
{
    [Fact]
    public void Constructor_WithNullId_ShouldThrowArgumentNullException()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        Should.Throw<ArgumentNullException>(() => new SkillMatchNode(null!, "Test", mockRegistry.Object));
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowArgumentNullException()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        Should.Throw<ArgumentNullException>(() => new SkillMatchNode("id", null!, mockRegistry.Object));
    }

    [Fact]
    public void Constructor_WithNullRegistry_ShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new SkillMatchNode("id", "Test", null!));
    }

    [Fact]
    public async Task ExecuteAsync_WithMatchingSkills_ShouldReturnMatches()
    {
        // Arrange
        var matches = new List<SkillMatch>
        {
            new("skill1", "Skill 1", 0.9, "Description 1"),
            new("skill2", "Skill 2", 0.7, "Description 2")
        };
        var mockRegistry = new Mock<ISkillRegistry>();
        mockRegistry.Setup(r => r.MatchSkillsAsync("test query", It.IsAny<CancellationToken>()))
            .ReturnsAsync(matches);

        var node = new SkillMatchNode("skill_match", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("test query");

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var output = (IDictionary<string, object?>)result.Output!;
        output.ShouldContainKey("matched_skill");
        output["matched_skill"].ShouldBe("skill1");
        output.ShouldContainKey("all_matches");
    }

    [Fact]
    public async Task ExecuteAsync_WithNoMatches_ShouldReturnEmptyMatch()
    {
        // Arrange
        var mockRegistry = new Mock<ISkillRegistry>();
        mockRegistry.Setup(r => r.MatchSkillsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SkillMatch>());

        var node = new SkillMatchNode("skill_match", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("test query");

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var output = (IDictionary<string, object?>)result.Output!;
        output["matched_skill"].ShouldBe(string.Empty);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellation_ShouldReturnCancelledResult()
    {
        // Arrange
        var mockRegistry = new Mock<ISkillRegistry>();
        var node = new SkillMatchNode("skill_match", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("test query");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var result = await node.ExecuteAsync(state, cts.Token);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Execution cancelled");
    }

    [Fact]
    public async Task ExecuteAsync_WithWrongStateType_ShouldReturnFailedResult()
    {
        // Arrange
        var mockRegistry = new Mock<ISkillRegistry>();
        var node = new SkillMatchNode("skill_match", "Skill Match", mockRegistry.Object);
        // Create a custom IState implementation that is not WorkflowState
        var customState = new CustomState();

        // Act
        var result = await node.ExecuteAsync(customState);

        // Assert - should return failed result with error message
        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldContain("Expected WorkflowState");
    }

    private class CustomState : IState
    {
        public object? Input { get; set; }
        public IReadOnlyList<object> Messages { get; set; } = new List<object>();
        public IDictionary<string, object> Context { get; } = new Dictionary<string, object>();
        public WorkflowStatus Status { get; set; }
        public Exception? Error { get; set; }
    }
}

public class WebSearchNodeTests
{
    [Fact]
    public void Constructor_WithNullId_ShouldThrowArgumentNullException()
    {
        var mockService = new Mock<IWebSearchService>();
        Should.Throw<ArgumentNullException>(() => new WebSearchNode(null!, "Test", mockService.Object));
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowArgumentNullException()
    {
        var mockService = new Mock<IWebSearchService>();
        Should.Throw<ArgumentNullException>(() => new WebSearchNode("id", null!, mockService.Object));
    }

    [Fact]
    public void Constructor_WithNullService_ShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new WebSearchNode("id", "Test", null!));
    }

    [Fact]
    public async Task ExecuteAsync_WithResults_ShouldReturnFormattedResults()
    {
        // Arrange
        var searchResults = new List<WebSearchResult>
        {
            new("Title 1", "https://example.com/1", "Snippet 1", "Source 1"),
            new("Title 2", "https://example.com/2", "Snippet 2", "Source 2")
        };
        var mockService = new Mock<IWebSearchService>();
        mockService.Setup(s => s.SearchAsync("test query", 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(searchResults);

        var node = new WebSearchNode("web_search", "Web Search", mockService.Object, 10);
        var state = WorkflowState.Initial.WithInput("test query");

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var output = (IDictionary<string, object?>)result.Output!;
        output.ShouldContainKey("web_search_results");
        var results = output["web_search_results"]!.ToString();
        results.ShouldContain("Title 1");
        results.ShouldContain("https://example.com/1");
        results.ShouldContain("Snippet 1");
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellation_ShouldReturnCancelledResult()
    {
        // Arrange
        var mockService = new Mock<IWebSearchService>();
        var node = new WebSearchNode("web_search", "Web Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("test query");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var result = await node.ExecuteAsync(state, cts.Token);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Execution cancelled");
    }
}

public class RagSearchNodeTests
{
    [Fact]
    public void Constructor_WithNullId_ShouldThrowArgumentNullException()
    {
        var mockService = new Mock<IRagService>();
        Should.Throw<ArgumentNullException>(() => new RagSearchNode(null!, "Test", mockService.Object));
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowArgumentNullException()
    {
        var mockService = new Mock<IRagService>();
        Should.Throw<ArgumentNullException>(() => new RagSearchNode("id", null!, mockService.Object));
    }

    [Fact]
    public void Constructor_WithNullService_ShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new RagSearchNode("id", "Test", null!));
    }

    [Fact]
    public async Task ExecuteAsync_WithResults_ShouldReturnRagResults()
    {
        // Arrange
        var searchResults = new List<RagResult>
        {
            new("Content 1", "Source 1", 0.9, 0),
            new("Content 2", "Source 2", 0.8, 1)
        };
        var mockService = new Mock<IRagService>();
        mockService.Setup(s => s.SearchAsync("test query", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(searchResults);

        var node = new RagSearchNode("rag_search", "RAG Search", mockService.Object, 5);
        var state = WorkflowState.Initial.WithInput("test query");

        // Act
        var result = await node.ExecuteAsync(state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var output = (IDictionary<string, object?>)result.Output!;
        output.ShouldContainKey("rag_results");
        output.ShouldContainKey("rag_sources");
        var sources = output["rag_sources"] as List<string>;
        sources.ShouldContain("Source 1");
        sources.ShouldContain("Source 2");
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellation_ShouldReturnCancelledResult()
    {
        // Arrange
        var mockService = new Mock<IRagService>();
        var node = new RagSearchNode("rag_search", "RAG Search", mockService.Object);
        var state = WorkflowState.Initial.WithInput("test query");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var result = await node.ExecuteAsync(state, cts.Token);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Execution cancelled");
    }
}
