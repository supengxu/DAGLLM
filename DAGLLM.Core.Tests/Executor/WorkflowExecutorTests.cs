using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Executor;

public class WorkflowExecutorTests
{
    private readonly WorkflowExecutor _executor = new();

    [Fact]
    public async Task ExecuteAsync_WithNullGraph_ShouldThrowArgumentNullException()
    {
        // Arrange
        var state = WorkflowState.Initial;

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _executor.ExecuteAsync(null!, state));
    }

    [Fact]
    public async Task ExecuteAsync_WithNullState_ShouldThrowArgumentNullException()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1");
        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _executor.ExecuteAsync(graph, null!));
    }

    [Fact]
    public async Task ExecuteAsync_WithNoEntryNode_ShouldThrowInvalidOperationException()
    {
        // Arrange - create graph manually without entry
        var mockNode = CreateMockNode("node1", "Node 1");
        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode);
        // Bypass validation to test executor
        var mockGraph = new Mock<IGraph>();
        mockGraph.Setup(g => g.EntryNode).Returns((INode?)null);
        mockGraph.Setup(g => g.Nodes).Returns(new[] { mockNode });
        mockGraph.Setup(g => g.Edges).Returns(Array.Empty<IEdge>());
        var state = WorkflowState.Initial;

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await _executor.ExecuteAsync(mockGraph.Object, state));
    }

    [Fact]
    public async Task ExecuteAsync_WithSingleNode_ShouldExecuteAndComplete()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1", true, new Dictionary<string, object?> { ["result"] = "success" });
        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        var result = await _executor.ExecuteAsync(graph, state);

        // Assert
        result.Status.ShouldBe(WorkflowStatus.Completed);
        result.Context.ShouldContainKey("result");
        result.Context["result"].ShouldBe("success");
    }

    [Fact]
    public async Task ExecuteAsync_WithTwoNodes_ShouldExecuteBoth()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1", true, new Dictionary<string, object?> { ["step1"] = "done" });
        var mockNode2 = CreateMockNode("node2", "Node 2", true, new Dictionary<string, object?> { ["step2"] = "done" });

        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode1)
            .AddNode("node2", "Node 2", mockNode2)
            .AddEdge(new HardEdge("node1", "node2"))
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        var result = await _executor.ExecuteAsync(graph, state);

        // Assert
        result.Status.ShouldBe(WorkflowStatus.Completed);
        result.Context.ShouldContainKey("step1");
        result.Context.ShouldContainKey("step2");
    }

    [Fact]
    public async Task ExecuteAsync_WithFailingNode_ShouldSetFailedStatus()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1", false, null, "Something went wrong");
        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        var result = await _executor.ExecuteAsync(graph, state);

        // Assert
        result.Status.ShouldBe(WorkflowStatus.Failed);
        result.Error.ShouldNotBeNull();
        result.Error!.Message.ShouldContain("Something went wrong");
    }

    [Fact]
    public async Task ExecuteAsync_WithConditionalEdge_ShouldRouteCorrectly()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1", true, new Dictionary<string, object?> { ["branch"] = "A" });
        var mockNodeA = CreateMockNode("nodeA", "Branch A", true, new Dictionary<string, object?> { ["result"] = "A" });

        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode1)
            .AddNode("nodeA", "Branch A", mockNodeA)
                .AddEdge(new ConditionalEdge("node1", s => "nodeA", new[] { "nodeA" }))
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        var result = await _executor.ExecuteAsync(graph, state);

        // Assert
        result.Status.ShouldBe(WorkflowStatus.Completed);
        result.Context.ShouldContainKey("result");
        result.Context["result"].ShouldBe("A");
    }

    [Fact]
    public async Task ExecuteAsync_WithCheckpointer_ShouldSaveState()
    {
        // Arrange
        var mockCheckpointer = new Mock<ICheckpointer>();
        var executor = new WorkflowExecutor(mockCheckpointer.Object, null, "test-workflow");
        var mockNode = CreateMockNode("node1", "Node 1", true, new Dictionary<string, object?> { ["result"] = "success" });

        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        await executor.ExecuteAsync(graph, state);

        // Assert
        mockCheckpointer.Verify(c => c.SaveAsync("test-workflow", It.IsAny<IState>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task ExecuteAsync_WithEventStream_ShouldEmitEvents()
    {
        // Arrange
        var mockEventStream = new Mock<IEventStream>();
        var executor = new WorkflowExecutor(null, mockEventStream.Object);
        var mockNode = CreateMockNode("node1", "Node 1", true, new Dictionary<string, object?> { ["result"] = "success" });

        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;

        // Act
        await executor.ExecuteAsync(graph, state);

        // Assert
        mockEventStream.Verify(e => e.EmitAsync(It.Is<IWorkflowEvent>(evt => evt.EventType == "node_start"), It.IsAny<CancellationToken>()), Times.Once);
        mockEventStream.Verify(e => e.EmitAsync(It.Is<IWorkflowEvent>(evt => evt.EventType == "node_complete"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellation_ShouldSetCancelledStatus()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1", true, null);
        var builder = new GraphBuilder()
            .AddNode("node1", "Node 1", mockNode)
            .SetEntry("node1");
        var graph = builder.Build();
        var state = WorkflowState.Initial;
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(async () =>
            await _executor.ExecuteAsync(graph, state, cts.Token));
    }

    [Fact]
    public void WorkflowEvent_NodeStart_ShouldCreateEvent()
    {
        // Act
        var evt = WorkflowEvent.NodeStart("node1", "Test Node");

        // Assert
        evt.EventType.ShouldBe("node_start");
        evt.NodeId.ShouldBe("node1");
        evt.Data["node_name"].ShouldBe("Test Node");
    }

    [Fact]
    public void WorkflowEvent_NodeComplete_ShouldCreateEvent()
    {
        // Arrange
        var mockResult = new Mock<INodeResult>();
        mockResult.Setup(r => r.IsSuccess).Returns(true);
        mockResult.Setup(r => r.Output).Returns(new Dictionary<string, object?> { ["result"] = "value" });
        mockResult.Setup(r => r.ErrorMessage).Returns((string?)null);

        // Act
        var evt = WorkflowEvent.NodeComplete("node1", "Test Node", mockResult.Object);

        // Assert
        evt.EventType.ShouldBe("node_complete");
        evt.NodeId.ShouldBe("node1");
        evt.Data["success"].ShouldBe(true);
    }

    [Fact]
    public void WorkflowEvent_StateUpdate_ShouldCreateEvent()
    {
        // Act
        var evt = WorkflowEvent.StateUpdate("node1", new Dictionary<string, object> { ["key"] = "value" });

        // Assert
        evt.EventType.ShouldBe("state_update");
        evt.NodeId.ShouldBe("node1");
        evt.Data["key"].ShouldBe("value");
    }

    [Fact]
    public void WorkflowEvent_Error_ShouldCreateEvent()
    {
        // Arrange
        var exception = new InvalidOperationException("Something went wrong");

        // Act
        var evt = WorkflowEvent.Error("node1", exception);

        // Assert
        evt.EventType.ShouldBe("error");
        evt.NodeId.ShouldBe("node1");
        evt.Data["message"].ShouldBe("Something went wrong");
        evt.Data["exception_type"].ShouldBe("InvalidOperationException");
    }

    private static INode CreateMockNode(string id, string name, bool isSuccess = true, Dictionary<string, object?>? output = null, string? errorMessage = null)
    {
        var mock = new Mock<INode>();
        mock.Setup(n => n.Id).Returns(id);
        mock.Setup(n => n.Name).Returns(name);
        mock.Setup(n => n.ExecuteAsync(It.IsAny<IState>(), It.IsAny<CancellationToken>()))
            .Returns((IState s, CancellationToken ct) =>
            {
                var result = new Mock<INodeResult>();
                result.Setup(r => r.IsSuccess).Returns(isSuccess);
                result.Setup(r => r.Output).Returns(output);
                result.Setup(r => r.ErrorMessage).Returns(errorMessage);
                return Task.FromResult(result.Object);
            });
        return mock.Object;
    }
}
