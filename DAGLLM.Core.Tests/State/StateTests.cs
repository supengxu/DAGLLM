using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.State;

public class WorkflowStateTests
{
    [Fact]
    public void Initial_ShouldHaveDefaultValues()
    {
        // Act
        var state = WorkflowState.Initial;

        // Assert
        state.Input.ShouldBeNull();
        state.Messages.ShouldBeEmpty();
        state.Context.ShouldBeEmpty();
        state.Status.ShouldBe(WorkflowStatus.NotStarted);
        state.Error.ShouldBeNull();
    }

    [Fact]
    public void WithInput_ShouldCreateNewStateWithInput()
    {
        // Arrange
        var state = WorkflowState.Initial;

        // Act
        var newState = state.WithInput("test input");

        // Assert
        newState.Input.ShouldBe("test input");
        newState.ShouldNotBe(state); // Should be a new instance
    }

    [Fact]
    public void WithMessages_ShouldCreateNewStateWithMessages()
    {
        // Arrange
        var state = WorkflowState.Initial;
        var messages = new List<ChatMessage> { new(ChatRole.User, "Hello") };

        // Act
        var newState = state.WithMessages(messages);

        // Assert
        newState.Messages.Count.ShouldBe(1);
        newState.Messages[0].Content.ShouldBe("Hello");
    }

    [Fact]
    public void WithContext_ShouldCreateNewStateWithContext()
    {
        // Arrange
        var state = WorkflowState.Initial;
        var context = new Dictionary<string, object> { ["key"] = "value" };

        // Act
        var newState = state.WithContext(context);

        // Assert
        newState.Context["key"].ShouldBe("value");
    }

    [Fact]
    public void WithStatus_ShouldCreateNewStateWithStatus()
    {
        // Arrange
        var state = WorkflowState.Initial;

        // Act
        var newState = state.WithStatus(WorkflowStatus.Running);

        // Assert
        newState.Status.ShouldBe(WorkflowStatus.Running);
    }

    [Fact]
    public void WithError_ShouldCreateNewStateWithError()
    {
        // Arrange
        var state = WorkflowState.Initial;

        // Act
        var newState = state.WithError("Something went wrong");

        // Assert
        newState.Error.ShouldBe("Something went wrong");
    }

    [Fact]
    public void AppendMessage_ShouldAddMessageToList()
    {
        // Arrange
        var state = WorkflowState.Initial;
        var message = new ChatMessage(ChatRole.User, "Hello");

        // Act
        var newState = state.AppendMessage(message);

        // Assert
        newState.Messages.Count.ShouldBe(1);
        newState.Messages[0].Role.ShouldBe(ChatRole.User);
        newState.Messages[0].Content.ShouldBe("Hello");
    }

    [Fact]
    public void AppendMessage_MultipleTimes_ShouldPreserveOrder()
    {
        // Arrange
        var state = WorkflowState.Initial;
        var message1 = new ChatMessage(ChatRole.User, "First");
        var message2 = new ChatMessage(ChatRole.Assistant, "Second");

        // Act
        var newState = state.AppendMessage(message1).AppendMessage(message2);

        // Assert
        newState.Messages.Count.ShouldBe(2);
        newState.Messages[0].Content.ShouldBe("First");
        newState.Messages[1].Content.ShouldBe("Second");
    }

    [Fact]
    public void MergeContext_ShouldMergeNewValues()
    {
        // Arrange
        var state = WorkflowState.Initial.WithContext(new Dictionary<string, object> { ["existing"] = "value" });
        var updates = new Dictionary<string, object> { ["new"] = "newValue" };

        // Act
        var newState = state.MergeContext(updates);

        // Assert
        newState.Context["existing"].ShouldBe("value");
        newState.Context["new"].ShouldBe("newValue");
    }

    [Fact]
    public void MergeContext_WithExistingKey_ShouldOverwrite()
    {
        // Arrange
        var state = WorkflowState.Initial.WithContext(new Dictionary<string, object> { ["key"] = "old" });
        var updates = new Dictionary<string, object> { ["key"] = "new" };

        // Act
        var newState = state.MergeContext(updates);

        // Assert
        newState.Context["key"].ShouldBe("new");
    }

    [Fact]
    public void MergeContext_WithNullUpdates_ShouldThrowArgumentNullException()
    {
        // Arrange
        var state = WorkflowState.Initial;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => state.MergeContext(null!));
    }

    [Fact]
    public void IState_Context_ShouldReturnMutableDictionary()
    {
        // Arrange
        var state = WorkflowState.Initial;
        var iState = (IState)state;

        // Act
        iState.Context["new_key"] = "new_value";

        // Assert
        state.Context["new_key"].ShouldBe("new_value");
    }

    [Fact]
    public void ChatMessage_ShouldStoreRoleAndContent()
    {
        // Act
        var message = new ChatMessage(ChatRole.Assistant, "Hello");

        // Assert
        message.Role.ShouldBe(ChatRole.Assistant);
        message.Content.ShouldBe("Hello");
    }

    [Fact]
    public void ChatRole_ShouldHaveExpectedValues()
    {
        // Assert
        ChatRole.System.ShouldBeDefined();
        ChatRole.User.ShouldBeDefined();
        ChatRole.Assistant.ShouldBeDefined();
        ChatRole.Tool.ShouldBeDefined();
    }
}

public class StateReducerRegistryTests
{
    [Fact]
    public void Constructor_ShouldRegisterDefaultReducers()
    {
        // Act
        var registry = new StateReducerRegistry();

        // Assert - should not throw when reducing with defaults
        var result = registry.Reduce("Input", "existing", "new");
        result.ShouldBe("new");
    }

    [Fact]
    public void Register_ShouldRegisterReducerForField()
    {
        // Arrange
        var registry = new StateReducerRegistry();
        var reducer = new ReplaceReducer<int>();

        // Act
        registry.Register("count", reducer);
        var result = registry.Reduce("count", 10, 20);

        // Assert
        result.ShouldBe(20);
    }

    [Fact]
    public void Reduce_WithNoRegisteredReducer_ShouldReturnNewValue()
    {
        // Arrange
        var registry = new StateReducerRegistry();

        // Act
        var result = registry.Reduce("unknown", "existing", "new");

        // Assert
        result.ShouldBe("new");
    }

    [Fact]
    public void Reduce_WithNullNewValue_ShouldReturnExisting()
    {
        // Arrange
        var registry = new StateReducerRegistry();

        // Act
        var result = registry.Reduce("unknown", "existing", null);

        // Assert
        result.ShouldBe("existing");
    }

    [Fact]
    public void Reduce_Generic_WithMatchingType_ShouldReturnTypedValue()
    {
        // Arrange
        var registry = new StateReducerRegistry();

        // Act
        var result = registry.Reduce<int>("count", 10, 20);

        // Assert
        result.ShouldBe(20);
    }

    [Fact]
    public void Reduce_Generic_WithNullNewValue_ShouldReturnExisting()
    {
        // Arrange
        var registry = new StateReducerRegistry();

        // Act
        var result = registry.Reduce<int?>("count", 10, null);

        // Assert
        result.ShouldBe(10);
    }
}

public class ReplaceReducerTests
{
    [Fact]
    public void Reduce_WithNewValue_ShouldReturnNewValue()
    {
        // Arrange
        var reducer = new ReplaceReducer<string>();

        // Act
        var result = reducer.Reduce("old", "new");

        // Assert
        result.ShouldBe("new");
    }

    [Fact]
    public void Reduce_WithNullNewValue_ShouldReturnExisting()
    {
        // Arrange
        var reducer = new ReplaceReducer<string>();

        // Act
        var result = reducer.Reduce("existing", null);

        // Assert
        result.ShouldBe("existing");
    }

    [Fact]
    public void Reduce_WithIncompatibleType_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var reducer = new ReplaceReducer<int>();

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => reducer.Reduce(10, "string"));
    }
}

public class AppendReducerTests
{
    [Fact]
    public void Reduce_WithEnumerable_ShouldAppendAll()
    {
        // Arrange
        var reducer = new AppendReducer<int>();
        var existing = new List<int> { 1, 2 };
        var newItems = new List<int> { 3, 4 };

        // Act
        var result = reducer.Reduce(existing, newItems);

        // Assert
        result.ShouldBe(new[] { 1, 2, 3, 4 });
    }

    [Fact]
    public void Reduce_WithSingleItem_ShouldAppendItem()
    {
        // Arrange
        var reducer = new AppendReducer<int>();
        var existing = new List<int> { 1, 2 };

        // Act
        var result = reducer.Reduce(existing, 3);

        // Assert
        result.ShouldBe(new[] { 1, 2, 3 });
    }

    [Fact]
    public void Reduce_WithNullExisting_ShouldCreateNewList()
    {
        // Arrange
        var reducer = new AppendReducer<int>();
        var newItems = new List<int> { 1, 2 };

        // Act
        var result = reducer.Reduce(null, newItems);

        // Assert
        result.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void Reduce_WithNullNewValue_ShouldReturnExisting()
    {
        // Arrange
        var reducer = new AppendReducer<int>();
        var existing = new List<int> { 1, 2 };

        // Act
        var result = reducer.Reduce(existing, null);

        // Assert
        result.ShouldBe(new[] { 1, 2 });
    }
}

public class MergeDictionaryReducerTests
{
    [Fact]
    public void Reduce_WithNewValues_ShouldMerge()
    {
        // Arrange
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["a"] = 1 };
        var newDict = new Dictionary<string, object> { ["b"] = 2 };

        // Act
        var result = reducer.Reduce(existing, newDict);

        // Assert
        result["a"].ShouldBe(1);
        result["b"].ShouldBe(2);
    }

    [Fact]
    public void Reduce_WithExistingKey_ShouldOverwrite()
    {
        // Arrange
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["a"] = 1 };
        var newDict = new Dictionary<string, object> { ["a"] = 2 };

        // Act
        var result = reducer.Reduce(existing, newDict);

        // Assert
        result["a"].ShouldBe(2);
    }

    [Fact]
    public void Reduce_WithNullExisting_ShouldCreateNewDictionary()
    {
        // Arrange
        var reducer = new MergeDictionaryReducer();
        var newDict = new Dictionary<string, object> { ["a"] = 1 };

        // Act
        var result = reducer.Reduce(null, newDict);

        // Assert
        result["a"].ShouldBe(1);
    }

    [Fact]
    public void Reduce_WithNullNewValue_ShouldReturnExisting()
    {
        // Arrange
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["a"] = 1 };

        // Act
        var result = reducer.Reduce(existing, null);

        // Assert
        result["a"].ShouldBe(1);
    }

    [Fact]
    public void Reduce_ShouldNotModifyExistingDictionary()
    {
        // Arrange
        var reducer = new MergeDictionaryReducer();
        var existing = new Dictionary<string, object> { ["a"] = 1 };
        var newDict = new Dictionary<string, object> { ["b"] = 2 };

        // Act
        var result = reducer.Reduce(existing, newDict);

        // Assert
        existing.ShouldNotContainKey("b");
        result.ShouldContainKey("b");
    }
}

// Helper extension for Shouldly
public static class ShouldlyExtensions
{
    public static void ShouldBeDefined(this Enum enumValue)
    {
        ArgumentNullException.ThrowIfNull(enumValue);
        Enum.IsDefined(enumValue.GetType(), enumValue).ShouldBeTrue();
    }
}
