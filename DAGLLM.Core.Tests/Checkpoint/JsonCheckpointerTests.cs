using DAGLLM.Core.Checkpoint;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Checkpoint;

public class JsonCheckpointerTests
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"dagllm-test-{Guid.NewGuid()}");

    public JsonCheckpointerTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Constructor_WithNullDirectory_ShouldThrowArgumentException()
    {
        Should.Throw<ArgumentException>(() => new JsonCheckpointer(null!));
    }

    [Fact]
    public void Constructor_WithEmptyDirectory_ShouldThrowArgumentException()
    {
        Should.Throw<ArgumentException>(() => new JsonCheckpointer(""));
    }

    [Fact]
    public void Constructor_WithWhitespaceDirectory_ShouldThrowArgumentException()
    {
        Should.Throw<ArgumentException>(() => new JsonCheckpointer("   "));
    }

    [Fact]
    public async Task SaveAsync_WithValidState_ShouldCreateFile()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial.WithInput("test").WithStatus(WorkflowStatus.Running);

        // Act
        await checkpointer.SaveAsync("workflow-1", state);

        // Assert
        var filePath = Path.Combine(_tempDir, "workflow-1", "latest.json");
        File.Exists(filePath).ShouldBeTrue();
    }

    [Fact]
    public async Task SaveAsync_WithNullWorkflowId_ShouldThrowArgumentException()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial;

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(async () =>
            await checkpointer.SaveAsync(null!, state));
    }

    [Fact]
    public async Task SaveAsync_WithNullState_ShouldThrowArgumentNullException()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await checkpointer.SaveAsync("workflow-1", null!));
    }

    [Fact]
    public async Task LoadAsync_WithExistingWorkflow_ShouldReturnState()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial.WithInput("test input").WithStatus(WorkflowStatus.Completed);
        await checkpointer.SaveAsync("workflow-1", state);

        // Act
        var loaded = await checkpointer.LoadAsync("workflow-1");

        // Assert
        loaded.ShouldNotBeNull();
        loaded!.Input.ShouldBe("test input");
        loaded.Status.ShouldBe(WorkflowStatus.Completed);
    }

    [Fact]
    public async Task LoadAsync_WithNonExistingWorkflow_ShouldReturnNull()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);

        // Act
        var loaded = await checkpointer.LoadAsync("non-existing");

        // Assert
        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task LoadAsync_WithNullWorkflowId_ShouldThrowArgumentException()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(async () =>
            await checkpointer.LoadAsync(null!));
    }

    [Fact]
    public async Task LoadAsync_WithCorruptJson_ShouldReturnNull()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var workflowDir = Path.Combine(_tempDir, "corrupt");
        Directory.CreateDirectory(workflowDir);
        await File.WriteAllTextAsync(Path.Combine(workflowDir, "latest.json"), "not valid json");

        // Act
        var loaded = await checkpointer.LoadAsync("corrupt");

        // Assert
        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithExistingWorkflow_ShouldRemoveDirectory()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial;
        await checkpointer.SaveAsync("to-delete", state);

        // Act
        await checkpointer.DeleteAsync("to-delete");

        // Assert
        var workflowDir = Path.Combine(_tempDir, "to-delete");
        Directory.Exists(workflowDir).ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistingWorkflow_ShouldNotThrow()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);

        // Act & Assert
        await checkpointer.DeleteAsync("non-existing");
    }

    [Fact]
    public async Task DeleteAsync_WithNullWorkflowId_ShouldThrowArgumentException()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(async () =>
            await checkpointer.DeleteAsync(null!));
    }

    [Fact]
    public async Task SaveAsync_ShouldSanitizeWorkflowId()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial;
        // Use path separators that should be sanitized on all platforms
        var workflowId = "path/with\\invalid";

        // Act
        await checkpointer.SaveAsync(workflowId, state);

        // Assert - should not throw and directory should exist with sanitized name
        var sanitizedDir = Path.Combine(_tempDir, "path_with_invalid");
        Directory.Exists(sanitizedDir).ShouldBeTrue();
    }

    [Fact]
    public async Task RoundTrip_ShouldPreserveAllState()
    {
        // Arrange
        var checkpointer = new JsonCheckpointer(_tempDir);
        var state = WorkflowState.Initial
            .WithInput("test input")
            .WithMessages(new List<ChatMessage>
            {
                new(ChatRole.User, "Hello"),
                new(ChatRole.Assistant, "Hi there")
            })
            .WithContext(new Dictionary<string, object>
            {
                ["key1"] = "value1",
                ["key2"] = 42
            })
            .WithStatus(WorkflowStatus.Completed)
            .WithError(null);

        // Act
        await checkpointer.SaveAsync("roundtrip", state);
        var loaded = await checkpointer.LoadAsync("roundtrip");

        // Assert
        loaded.ShouldNotBeNull();
        loaded!.Input.ShouldBe("test input");
        loaded.Messages.Count.ShouldBe(2);
        var msg0 = (ChatMessage)loaded.Messages[0];
        var msg1 = (ChatMessage)loaded.Messages[1];
        msg0.Role.ShouldBe(ChatRole.User);
        msg0.Content.ShouldBe("Hello");
        msg1.Role.ShouldBe(ChatRole.Assistant);
        loaded.Context["key1"].ShouldBe("value1");
        loaded.Context["key2"].ShouldBe(42);
        loaded.Status.ShouldBe(WorkflowStatus.Completed);
    }
}
