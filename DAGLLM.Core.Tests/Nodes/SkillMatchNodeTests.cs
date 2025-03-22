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

public class SkillMatchNodeTests
{
    [Fact]
    public async Task ExecuteAsync_WithQuery_ReturnsMatchedSkills()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        var matches = new List<SkillMatch>
        {
            new("skill-1", "Web Search", 0.95, "Search the web"),
            new("skill-2", "RAG Search", 0.85, "Search knowledge base")
        };

        mockRegistry
            .Setup(r => r.MatchSkillsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(matches);

        var node = new SkillMatchNode("skill-match-1", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("Find information about web search");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.Equal("skill-1", outputDict["matched_skill"]);
        Assert.NotNull(outputDict["all_matches"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoMatches_ReturnsEmptySkill()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        mockRegistry
            .Setup(r => r.MatchSkillsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SkillMatch>());

        var node = new SkillMatchNode("skill-match-2", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("Unknown query");

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Output);
        var outputDict = (Dictionary<string, object?>)result.Output;
        Assert.Equal(string.Empty, outputDict["matched_skill"]);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_ReturnsCancelledResult()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var node = new SkillMatchNode("skill-match-3", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput("Query");

        var result = await node.ExecuteAsync(state, cts.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal("Execution cancelled", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithNullInput_UsesEmptyString()
    {
        var mockRegistry = new Mock<ISkillRegistry>();
        mockRegistry
            .Setup(r => r.MatchSkillsAsync(string.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SkillMatch>());

        var node = new SkillMatchNode("skill-match-4", "Skill Match", mockRegistry.Object);
        var state = WorkflowState.Initial.WithInput(null);

        var result = await node.ExecuteAsync(state);

        Assert.True(result.IsSuccess);
    }
}