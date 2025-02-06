using DAGLLM.Core.Checkpoint;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Tests.Checkpoint;

public class JsonCheckpointerTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly JsonCheckpointer _checkpointer;

    public JsonCheckpointerTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), $"checkpoint_test_{Guid.NewGuid():N}");
        _checkpointer = new JsonCheckpointer(_testDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task SaveAsync_CreatesJsonFile()
    {
        var workflowId = "test-workflow-1";
        var state = WorkflowState.Initial.WithInput("test input");

        await _checkpointer.SaveAsync(workflowId, state);

        var filePath = Path.Combine(_testDirectory, workflowId, "latest.json");
        Assert.True(File.Exists(filePath));
    }

    [Fact]
    public async Task SaveAsync_SerializesStateCorrectly()
    {
        var workflowId = "test-workflow-2";
        var state = new WorkflowState(
            Input: "test input",
            Messages: new List<ChatMessage> { new(ChatRole.User, "Hello") },
            Context: new Dictionary<string, object> { ["key"] = "value" },
            Status: WorkflowStatus.Running,
            Error: null
        );

        await _checkpointer.SaveAsync(workflowId, state);

        var filePath = Path.Combine(_testDirectory, workflowId, "latest.json");
        var json = await File.ReadAllTextAsync(filePath);
        Assert.Contains("test input", json);
        Assert.Contains("Hello", json);
    }

    [Fact]
    public async Task LoadAsync_ReturnsNull_WhenNoCheckpoint()
    {
        var result = await _checkpointer.LoadAsync("non-existent-workflow");

        Assert.Null(result);
    }

    [Fact]
    public async Task LoadAsync_DeserializesStateCorrectly()
    {
        var workflowId = "test-workflow-3";
        var originalState = new WorkflowState(
            Input: "my input",
            Messages: new List<ChatMessage> 
            { 
                new(ChatRole.User, "Hi"),
                new(ChatRole.Assistant, "Hello")
            },
            Context: new Dictionary<string, object> { ["ctxKey"] = "ctxValue" },
            Status: WorkflowStatus.Completed,
            Error: null
        );

        await _checkpointer.SaveAsync(workflowId, originalState);
        var loadedState = await _checkpointer.LoadAsync(workflowId);

        Assert.NotNull(loadedState);
        Assert.Equal("my input", loadedState.Input);
        Assert.Equal(2, loadedState.Messages.Count);
        Assert.Equal("ctxValue", loadedState.Context["ctxKey"]);
        Assert.Equal(WorkflowStatus.Completed, loadedState.Status);
    }

    [Fact]
    public async Task DeleteAsync_RemovesWorkflowDirectory()
    {
        var workflowId = "test-workflow-4";
        var state = WorkflowState.Initial.WithInput("temp");

        await _checkpointer.SaveAsync(workflowId, state);
        var filePath = Path.Combine(_testDirectory, workflowId, "latest.json");
        Assert.True(File.Exists(filePath));

        await _checkpointer.DeleteAsync(workflowId);

        Assert.False(Directory.Exists(Path.Combine(_testDirectory, workflowId)));
    }

    [Fact]
    public async Task DeleteAsync_DoesNotThrow_WhenDirectoryNotExists()
    {
        await _checkpointer.DeleteAsync("non-existent-delete");
    }

    [Fact]
    public async Task SaveAsync_OverwritesExistingCheckpoint()
    {
        var workflowId = "test-workflow-5";

        var state1 = WorkflowState.Initial.WithInput("first");
        await _checkpointer.SaveAsync(workflowId, state1);

        var state2 = WorkflowState.Initial.WithInput("second");
        await _checkpointer.SaveAsync(workflowId, state2);

        var loaded = await _checkpointer.LoadAsync(workflowId);
        Assert.Equal("second", loaded?.Input);
    }

    [Fact]
    public async Task SaveAsync_SanitizesWorkflowId()
    {
        var workflowId = "test/normal/path";
        var state = WorkflowState.Initial.WithInput("test");

        await _checkpointer.SaveAsync(workflowId, state);

        var dirPath = Path.Combine(_testDirectory, "test_normal_path");
        Assert.True(Directory.Exists(dirPath));
    }

    [Fact]
    public async Task SaveAsync_HandlesComplexContext()
    {
        var workflowId = "test-workflow-6";
        var state = new WorkflowState(
            Input: null,
            Messages: new List<ChatMessage>(),
            Context: new Dictionary<string, object>
            {
                ["stringVal"] = "hello",
                ["intVal"] = 42,
                ["boolVal"] = true
            },
            Status: WorkflowStatus.Running,
            Error: null
        );

        await _checkpointer.SaveAsync(workflowId, state);
        var loaded = await _checkpointer.LoadAsync(workflowId);

        Assert.NotNull(loaded);
        Assert.Equal("hello", loaded.Context["stringVal"]?.ToString());
        Assert.Equal("42", loaded.Context["intVal"]?.ToString());
        Assert.Equal("True", loaded.Context["boolVal"]?.ToString());
    }

    [Fact]
    public async Task SaveAsync_HandlesErrorState()
    {
        var workflowId = "test-workflow-7";
        var state = new WorkflowState(
            Input: null,
            Messages: new List<ChatMessage>(),
            Context: new Dictionary<string, object>(),
            Status: WorkflowStatus.Failed,
            Error: "Something went wrong"
        );

        await _checkpointer.SaveAsync(workflowId, state);
        var loaded = await _checkpointer.LoadAsync(workflowId);

        Assert.NotNull(loaded);
        Assert.Equal(WorkflowStatus.Failed, loaded.Status);
        Assert.Equal("Something went wrong", loaded.Error?.Message);
    }

    [Fact]
    public async Task LoadAsync_ReturnsNull_WhenFileIsCorrupted()
    {
        var workflowId = "test-workflow-8";
        var dirPath = Path.Combine(_testDirectory, workflowId);
        Directory.CreateDirectory(dirPath);
        await File.WriteAllTextAsync(Path.Combine(dirPath, "latest.json"), "invalid json {");

        var result = await _checkpointer.LoadAsync(workflowId);

        Assert.Null(result);
    }
}