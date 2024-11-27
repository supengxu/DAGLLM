using DAGLLM.Core.State;
using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Tests.State;

public class ReplaceReducerTests
{
    [Fact]
    public void Reduce_WithMatchingType_ReturnsNewValue()
    {
        var reducer = new ReplaceReducer<string>();
        var result = reducer.Reduce("old", "new");
        Assert.Equal("new", result);
    }

    [Fact]
    public void Reduce_WithNull_ReturnsExisting()
    {
        var reducer = new ReplaceReducer<string>();
        var result = reducer.Reduce("existing", null);
        Assert.Equal("existing", result);
    }

    [Fact]
    public void Reduce_WithEnum_ReturnsNewValue()
    {
        var reducer = new ReplaceReducer<WorkflowStatus>();
        var result = reducer.Reduce(WorkflowStatus.NotStarted, WorkflowStatus.Running);
        Assert.Equal(WorkflowStatus.Running, result);
    }
}

public class AppendReducerTests
{
    [Fact]
    public void Reduce_WithNullList_ReturnsNewListWithItems()
    {
        var reducer = new AppendReducer<ChatMessage>();
        var msg = new ChatMessage(ChatRole.User, "Hello");
        var result = reducer.Reduce(null, msg);
        
        Assert.Single(result);
        Assert.Equal("Hello", result[0].Content);
    }

    [Fact]
    public void Reduce_WithExistingList_AppendsItems()
    {
        var reducer = new AppendReducer<ChatMessage>();
        var existing = new List<ChatMessage> { new ChatMessage(ChatRole.User, "First") };
        var newMsg = new ChatMessage(ChatRole.Assistant, "Second");
        var result = reducer.Reduce(existing, newMsg);
        
        Assert.Equal(2, result.Count);
        Assert.Equal("First", result[0].Content);
        Assert.Equal("Second", result[1].Content);
    }

    [Fact]
    public void Reduce_WithEnumerable_AppendsAllItems()
    {
        var reducer = new AppendReducer<ChatMessage>();
        var existing = new List<ChatMessage> { new ChatMessage(ChatRole.User, "First") };
        var newItems = new List<ChatMessage>
        {
            new(ChatRole.Assistant, "Second"),
            new(ChatRole.User, "Third")
        };
        var result = reducer.Reduce(existing, newItems);
        
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Reduce_DoesNotMutateOriginalList()
    {
        var reducer = new AppendReducer<ChatMessage>();
        var existing = new List<ChatMessage> { new ChatMessage(ChatRole.User, "First") };
        var msg = new ChatMessage(ChatRole.Assistant, "Second");
        var result = reducer.Reduce(existing, msg);
        
        Assert.Single(existing);
        Assert.Equal(2, result.Count);
    }
}

public class MergeDictionaryReducerTests
{
    [Fact]
    public void Reduce_WithNullDict_ReturnsNewDictWithItems()
    {
        var reducer = new MergeDictionaryReducer();
        var updates = new Dictionary<string, object> { ["key1"] = "value1" };
        var result = reducer.Reduce(null, updates);
        
        Assert.Equal("value1", result["key1"]);
    }

    [Fact]
    public void Reduce_WithExistingDict_MergesItems()
    {
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["key1"] = "old" };
        var updates = new Dictionary<string, object> { ["key2"] = "new" };
        var result = reducer.Reduce(existing, updates);
        
        Assert.Equal("old", result["key1"]);
        Assert.Equal("new", result["key2"]);
    }

    [Fact]
    public void Reduce_WithExistingKey_Overwrites()
    {
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["key1"] = "old" };
        var updates = new Dictionary<string, object> { ["key1"] = "updated" };
        var result = reducer.Reduce(existing, updates);
        
        Assert.Equal("updated", result["key1"]);
    }

    [Fact]
    public void Reduce_DoesNotMutateOriginalDict()
    {
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["key1"] = "old" };
        var updates = new Dictionary<string, object> { ["key2"] = "new" };
        var result = reducer.Reduce(existing, updates);
        
        Assert.False(existing.ContainsKey("key2"));
        Assert.True(result.ContainsKey("key2"));
    }
}

public class WorkflowStateTests
{
    [Fact]
    public void Initial_ReturnsCorrectDefaultValues()
    {
        var state = WorkflowState.Initial;
        
        Assert.Null(state.Input);
        Assert.Empty(state.Messages);
        Assert.Empty(state.Context);
        Assert.Equal(WorkflowStatus.NotStarted, state.Status);
        Assert.Null(state.Error);
    }

    [Fact]
    public void WithInput_CreatesNewState()
    {
        var state = WorkflowState.Initial;
        var newState = state.WithInput("test input");
        
        Assert.Equal("test input", newState.Input);
        Assert.Null(state.Input);
    }

    [Fact]
    public void AppendMessage_CreatesNewState()
    {
        var state = WorkflowState.Initial;
        var msg = new ChatMessage(ChatRole.User, "Hello");
        var newState = state.AppendMessage(msg);
        
        Assert.Single(newState.Messages);
        Assert.Empty(state.Messages);
    }

    [Fact]
    public void MergeContext_CreatesNewState()
    {
        var state = WorkflowState.Initial;
        var updates = new Dictionary<string, object> { ["key"] = "value" };
        var newState = state.MergeContext(updates);
        
        Assert.Equal("value", newState.Context["key"]);
        Assert.Empty(state.Context);
    }

    [Fact]
    public void Apply_UsesReducerRegistry()
    {
        var state = WorkflowState.Initial;
        var registry = new StateReducerRegistry();
        registry.RegisterForType<IReadOnlyList<ChatMessage>>(new AppendReducer<ChatMessage>());
        
        var outputs = new Dictionary<string, object?>
        {
            ["Messages"] = new List<ChatMessage> { new(ChatRole.User, "Test") }
        };
        
        var newState = state.Apply(outputs, registry);
        
        Assert.Single(newState.Messages);
    }

    [Fact]
    public void Apply_WithReplaceReducer_ReplacesValue()
    {
        var state = WorkflowState.Initial.WithStatus(WorkflowStatus.Running);
        var registry = new StateReducerRegistry();
        
        var outputs = new Dictionary<string, object?>
        {
            ["Status"] = WorkflowStatus.Completed
        };
        
        var newState = state.Apply(outputs, registry);
        
        Assert.Equal(WorkflowStatus.Completed, newState.Status);
    }
}

public class StateReducerRegistryTests
{
    [Fact]
    public void Register_AddsReducer()
    {
        var registry = new StateReducerRegistry();
        var reducer = new ReplaceReducer<string>();
        registry.Register<string>("testField", reducer);
        
        var result = registry.Reduce<string>("testField", "old", "new");
        
        Assert.Equal("new", result);
    }

    [Fact]
    public void RegisterForType_UsesReducerForMatchingType()
    {
        var registry = new StateReducerRegistry();
        registry.RegisterForType<string>(new ReplaceReducer<string>());
        
        var result = registry.Reduce<string>("anyField", "old", "new");
        
        Assert.Equal("new", result);
    }

    [Fact]
    public void Reduce_WithNoReducer_ReturnsNewValue()
    {
        var registry = new StateReducerRegistry();
        
        var result = registry.Reduce("unknownField", "old", "new");
        
        Assert.Equal("new", result);
    }
}