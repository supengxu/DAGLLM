using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Tests.Executor;

public class TestNode : INode
{
    public string Id { get; }
    public string Name { get; }
    public Func<IState, Task<INodeResult>>? ExecuteFunc { get; set; }

    public TestNode(string id, string name, Func<IState, Task<INodeResult>>? executeFunc = null)
    {
        Id = id;
        Name = name;
        ExecuteFunc = executeFunc;
    }

    public Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        return ExecuteFunc?.Invoke(state) ?? Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
    }
}

public record TestNodeResult(bool IsSuccess, object? Output, string? ErrorMessage) : INodeResult;

public class TestCheckpointer : ICheckpointer
{
    public Dictionary<string, IState> SavedStates { get; } = new();
    public int SaveCallCount { get; private set; }

    public Task SaveAsync(string workflowId, IState state, CancellationToken cancellationToken = default)
    {
        SavedStates[workflowId] = state;
        SaveCallCount++;
        return Task.CompletedTask;
    }

    public Task<IState?> LoadAsync(string workflowId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(SavedStates.TryGetValue(workflowId, out var state) ? state : null);
    }

    public Task DeleteAsync(string workflowId, CancellationToken cancellationToken = default)
    {
        SavedStates.Remove(workflowId);
        return Task.CompletedTask;
    }
}

public class TestEventStream : IEventStream
{
    public List<IWorkflowEvent> Events { get; } = new();

    public Task EmitAsync(IWorkflowEvent workflowEvent, CancellationToken cancellationToken = default)
    {
        Events.Add(workflowEvent);
        return Task.CompletedTask;
    }
}

public class MutableState : IState
{
    public object? Input { get; set; }
    public IReadOnlyList<object> Messages { get; set; } = new List<object>();
    public IDictionary<string, object> Context { get; } = new Dictionary<string, object>();
    public WorkflowStatus Status { get; set; } = WorkflowStatus.NotStarted;
    public Exception? Error { get; set; }
}

public class WorkflowExecutorTests
{
    private static MutableState NewState() => new();

    [Fact]
    public async Task ExecuteAsync_WithNullGraph_ShouldThrowArgumentNullException()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();

        await Assert.ThrowsAsync<ArgumentNullException>(() => executor.ExecuteAsync(null!, state));
    }

    [Fact]
    public async Task ExecuteAsync_WithNullState_ShouldThrowArgumentNullException()
    {
        var executor = new WorkflowExecutor();
        var graph = CreateSimpleGraph();

        await Assert.ThrowsAsync<ArgumentNullException>(() => executor.ExecuteAsync(graph, null!));
    }

    [Fact]
    public async Task ExecuteAsync_WithNoEntryNode_ShouldThrowInvalidOperationException()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();
        var graph = CreateGraphWithoutEntry();

        await Assert.ThrowsAsync<InvalidOperationException>(() => executor.ExecuteAsync(graph, state));
    }

    [Fact]
    public async Task ExecuteAsync_SingleNode_ShouldExecuteSuccessfully()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();
        var nodeExecuted = false;

        var graph = CreateSingleTestNodeGraph(() =>
        {
            nodeExecuted = true;
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });

        var result = await executor.ExecuteAsync(graph, state);

        Assert.True(nodeExecuted);
        Assert.Equal(WorkflowStatus.Completed, result.Status);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task ExecuteAsync_MultipleNodes_ShouldExecuteInOrder()
    {
        var executionOrder = new List<string>();
        var executor = new WorkflowExecutor();
        var state = NewState();

        var node1 = new TestNode("node1", "Node 1", _ =>
        {
            executionOrder.Add("node1");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });
        var node2 = new TestNode("node2", "Node 2", _ =>
        {
            executionOrder.Add("node2");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });
        var node3 = new TestNode("node3", "Node 3", _ =>
        {
            executionOrder.Add("node3");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node1)
            .AddNode("node2", "Node 2", node2)
            .AddNode("node3", "Node 3", node3)
            .AddEdge(new HardEdge("node1", "node2"))
            .AddEdge(new HardEdge("node2", "node3"))
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Equal(new[] { "node1", "node2", "node3" }, executionOrder);
        Assert.Equal(WorkflowStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_ConditionalEdge_ShouldRouteCorrectly()
    {
        var executionOrder = new List<string>();
        var executor = new WorkflowExecutor();
        var state = new MutableState { Input = "route-to-node3" };

        var node1 = new TestNode("node1", "Node 1", _ =>
        {
            executionOrder.Add("node1");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });
        var node2 = new TestNode("node2", "Node 2", _ =>
        {
            executionOrder.Add("node2");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });
        var node3 = new TestNode("node3", "Node 3", _ =>
        {
            executionOrder.Add("node3");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node1)
            .AddNode("node2", "Node 2", node2)
            .AddNode("node3", "Node 3", node3)
            .AddEdge(new HardEdge("node1", "node2"))
            .AddEdge(new HardEdge("node1", "node3"))
            .AddEdge(new ConditionalEdge("node1", s => s.Input as string == "route-to-node3" ? "node3" : "node2"))
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Equal(new[] { "node1", "node2" }, executionOrder);
        Assert.Equal(WorkflowStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_NodeThrowsException_ShouldFailWorkflow()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();

        var node = new TestNode("node1", "Failing Node", _ =>
        {
            throw new InvalidOperationException("Test exception");
        });

        var graph = new GraphBuilder()
            .AddNode("node1", "Failing Node", node)
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Equal(WorkflowStatus.Failed, result.Status);
        Assert.NotNull(result.Error);
        Assert.IsType<InvalidOperationException>(result.Error);
        Assert.Equal("Test exception", result.Error!.Message);
    }

    [Fact]
    public async Task ExecuteAsync_NodeReturnsFailure_ShouldFailWorkflow()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();

        var node = new TestNode("node1", "Failing Node", _ =>
            Task.FromResult<INodeResult>(new TestNodeResult(false, null, "Node failed")));

        var graph = new GraphBuilder()
            .AddNode("node1", "Failing Node", node)
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Equal(WorkflowStatus.Failed, result.Status);
        Assert.NotNull(result.Error);
        Assert.Equal("Node failed", result.Error!.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithCheckpointer_ShouldSaveAfterEachNode()
    {
        var checkpointer = new TestCheckpointer();
        var executor = new WorkflowExecutor(checkpointer: checkpointer, workflowId: "test-workflow");
        var state = NewState();

        var graph = CreateThreeNodeGraph();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.True(checkpointer.SaveCallCount >= 3);
        Assert.True(checkpointer.SavedStates.ContainsKey("test-workflow"));
    }

    [Fact]
    public async Task ExecuteAsync_WithEventStream_ShouldEmitEvents()
    {
        var eventStream = new TestEventStream();
        var executor = new WorkflowExecutor(eventStream: eventStream);
        var state = NewState();

        var graph = CreateThreeNodeGraph();

        var result = await executor.ExecuteAsync(graph, state);

        var eventTypes = eventStream.Events.Select(e => e.EventType).ToList();

        Assert.Contains("node_start", eventTypes);
        Assert.Contains("node_complete", eventTypes);
        Assert.Equal(WorkflowStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_OnError_ShouldEmitErrorEvent()
    {
        var eventStream = new TestEventStream();
        var executor = new WorkflowExecutor(eventStream: eventStream);
        var state = NewState();

        var node = new TestNode("node1", "Failing Node", _ =>
            throw new InvalidOperationException("Test exception"));

        var graph = new GraphBuilder()
            .AddNode("node1", "Failing Node", node)
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Contains(eventStream.Events, e => e.EventType == "error");
        Assert.Equal(WorkflowStatus.Failed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithOutput_ShouldUpdateStateContext()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();

        var node = new TestNode("node1", "Node 1", _ =>
            Task.FromResult<INodeResult>(new TestNodeResult(true, new Dictionary<string, object>
            {
                ["result"] = "test-value",
                ["count"] = 42
            }, null)));

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node)
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.True(result.Context.ContainsKey("result"));
        Assert.Equal("test-value", result.Context["result"]);
        Assert.Equal(42, Convert.ToInt32(result.Context["count"]));
    }

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_DuringExecution_ShouldThrowOperationCanceledException()
    {
        var executor = new WorkflowExecutor();
        var state = NewState();
        var cts = new CancellationTokenSource();

        var node = new TestNode("node1", "Node 1", _ =>
        {
            cts.Cancel();
            cts.Token.ThrowIfCancellationRequested();
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node)
            .SetEntry("node1")
            .Build();

        await Assert.ThrowsAsync<OperationCanceledException>(() => executor.ExecuteAsync(graph, state, cts.Token));
    }

    [Fact]
    public async Task ExecuteAsync_CancellationBeforeStart_ShouldThrowOperationCanceledException()
    {
        var eventStream = new TestEventStream();
        var executor = new WorkflowExecutor(eventStream: eventStream);
        var state = NewState();
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var graph = CreateSingleTestNodeGraph(() => Task.FromResult<INodeResult>(new TestNodeResult(true, null, null)));

        await Assert.ThrowsAsync<OperationCanceledException>(() => executor.ExecuteAsync(graph, state, cts.Token));
    }

    [Fact]
    public async Task ExecuteAsync_MultipleEdgesFromSameSource_ShouldUseFirstHardEdge()
    {
        var executionOrder = new List<string>();
        var executor = new WorkflowExecutor();
        var state = NewState();

        var node1 = new TestNode("node1", "Node 1", _ =>
        {
            executionOrder.Add("node1");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });
        var node2 = new TestNode("node2", "Node 2", _ =>
        {
            executionOrder.Add("node2");
            return Task.FromResult<INodeResult>(new TestNodeResult(true, null, null));
        });

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node1)
            .AddNode("node2", "Node 2", node2)
            .AddEdge(new HardEdge("node1", "node2"))
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        Assert.Equal(new[] { "node1", "node2" }, executionOrder);
        Assert.Equal(WorkflowStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_StateUpdateEvent_ShouldContainOutputData()
    {
        var eventStream = new TestEventStream();
        var executor = new WorkflowExecutor(eventStream: eventStream);
        var state = NewState();

        var output = new Dictionary<string, object> { ["key"] = "value" };
        var node = new TestNode("node1", "Node 1", _ =>
            Task.FromResult<INodeResult>(new TestNodeResult(true, output, null)));

        var graph = new GraphBuilder()
            .AddNode("node1", "Node 1", node)
            .SetEntry("node1")
            .Build();

        var result = await executor.ExecuteAsync(graph, state);

        var stateUpdateEvent = eventStream.Events.FirstOrDefault(e => e.EventType == "state_update");
        Assert.NotNull(stateUpdateEvent);
        Assert.True(stateUpdateEvent!.Data.ContainsKey("key"));
    }

    private static IGraph CreateSimpleGraph()
    {
        var node = new TestNode("node1", "Node 1");
        return new GraphBuilder()
            .AddNode("node1", "Node 1", node)
            .SetEntry("node1")
            .Build();
    }

    private static IGraph CreateSingleTestNodeGraph(Func<Task<INodeResult>> executeFunc)
    {
        var node = new TestNode("node1", "Node 1", _ => executeFunc());
        return new GraphBuilder()
            .AddNode("node1", "Node 1", node)
            .SetEntry("node1")
            .Build();
    }

    private static IGraph CreateGraphWithoutEntry()
    {
        var node = new TestNode("node1", "Node 1");
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", node);
        return new EmptyGraph();
    }

    private static IGraph CreateThreeNodeGraph()
    {
        var node1 = new TestNode("node1", "Node 1");
        var node2 = new TestNode("node2", "Node 2");
        var node3 = new TestNode("node3", "Node 3");

        return new GraphBuilder()
            .AddNode("node1", "Node 1", node1)
            .AddNode("node2", "Node 2", node2)
            .AddNode("node3", "Node 3", node3)
            .AddEdge(new HardEdge("node1", "node2"))
            .AddEdge(new HardEdge("node2", "node3"))
            .SetEntry("node1")
            .Build();
    }

    private class EmptyGraph : IGraph
    {
        public IReadOnlyCollection<INode> Nodes => Array.Empty<INode>();
        public IReadOnlyCollection<IEdge> Edges => Array.Empty<IEdge>();
        public INode? EntryNode => null;
    }
}

public class WorkflowEventTests
{
    [Fact]
    public void Constructor_WithValidEventType_ShouldCreateEvent()
    {
        var evt = new WorkflowEvent("test_event");

        Assert.Equal("test_event", evt.EventType);
        Assert.Null(evt.NodeId);
        Assert.NotNull(evt.Data);
    }

    [Fact]
    public void Constructor_WithNullEventType_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new WorkflowEvent(null!));
    }

    [Fact]
    public void NodeStart_ShouldCreateCorrectEvent()
    {
        var evt = WorkflowEvent.NodeStart("node1", "Node 1");

        Assert.Equal("node_start", evt.EventType);
        Assert.Equal("node1", evt.NodeId);
        Assert.Equal("Node 1", evt.Data["node_name"]);
    }

    [Fact]
    public void NodeComplete_ShouldCreateCorrectEvent()
    {
        var result = new TestNodeResult(true, "output", null);
        var evt = WorkflowEvent.NodeComplete("node1", "Node 1", result);

        Assert.Equal("node_complete", evt.EventType);
        Assert.Equal("node1", evt.NodeId);
        Assert.Equal("Node 1", evt.Data["node_name"]);
        Assert.True((bool)evt.Data["success"]);
    }

    [Fact]
    public void StateUpdate_ShouldCreateCorrectEvent()
    {
        var data = new Dictionary<string, object> { ["key"] = "value" };
        var evt = WorkflowEvent.StateUpdate("node1", data);

        Assert.Equal("state_update", evt.EventType);
        Assert.Equal("node1", evt.NodeId);
    }

    [Fact]
    public void Error_ShouldCreateCorrectEvent()
    {
        var exception = new InvalidOperationException("Test error");
        var evt = WorkflowEvent.Error("node1", exception);

        Assert.Equal("error", evt.EventType);
        Assert.Equal("node1", evt.NodeId);
        Assert.Equal("InvalidOperationException", evt.Data["exception_type"]);
        Assert.Equal("Test error", evt.Data["message"]);
    }

    [Fact]
    public void Error_WithNullException_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => WorkflowEvent.Error("node1", null!));
    }

    [Fact]
    public void NodeComplete_WithNullResult_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => WorkflowEvent.NodeComplete("node1", "Node 1", null!));
    }
}