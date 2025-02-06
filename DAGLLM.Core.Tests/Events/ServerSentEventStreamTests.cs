using System.Text.Json;
using DAGLLM.Core.Events;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;

namespace DAGLLM.Core.Tests.Events;

public class ServerSentEventStreamTests
{
    private readonly ServerSentEventStream _eventStream;

    public ServerSentEventStreamTests()
    {
        _eventStream = new ServerSentEventStream();
    }

    private static HttpResponse CreateMockResponse(out MemoryStream stream)
    {
        stream = new MemoryStream();
        
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;

        return httpContext.Response;
    }

    [Fact]
    public void AddSubscriber_ShouldReturnSubscriberId()
    {
        // Arrange
        using var stream = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;
        
        // Act
        var subscriberId = _eventStream.AddSubscriber("exec-1", httpContext.Response);

        // Assert
        Assert.NotEqual(Guid.Empty, subscriberId);
    }

    [Fact]
    public async Task EmitAsync_ShouldSendEventToSubscriber()
    {
        // Arrange
        using var stream = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;

        var executionId = "exec-1";
        var subscriberId = _eventStream.AddSubscriber(executionId, httpContext.Response);
        
        var workflowEvent = WorkflowEvent.NodeStart("node-1", "TestNode");

        // Act
        await _eventStream.EmitAsync(executionId, workflowEvent);
        
        // Give time for the event to be processed
        await Task.Delay(100);

        // Assert
        stream.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();

        Assert.StartsWith("data: ", content);
        Assert.Contains("node_start", content);
        Assert.Contains("node-1", content);
    }

    [Fact]
    public async Task EmitAsync_MultipleSubscribers_ShouldSendToAll()
    {
        // Arrange
        var executionId = "exec-1";

        using var stream1 = new MemoryStream();
        var httpContext1 = new DefaultHttpContext();
        httpContext1.Response.Body = stream1;

        using var stream2 = new MemoryStream();
        var httpContext2 = new DefaultHttpContext();
        httpContext2.Response.Body = stream2;

        _eventStream.AddSubscriber(executionId, httpContext1.Response);
        // Give time for the first subscriber to start streaming
        await Task.Delay(50);
        _eventStream.AddSubscriber(executionId, httpContext2.Response);
        // Give time for the second subscriber to start streaming
        await Task.Delay(50);

        var workflowEvent = WorkflowEvent.StateUpdate("node-1");

        // Act
        await _eventStream.EmitAsync(executionId, workflowEvent);
        // Give time for events to be streamed to both subscribers
        await Task.Delay(150);

        // Assert
        stream1.Seek(0, SeekOrigin.Begin);
        using var reader1 = new StreamReader(stream1);
        var content1 = await reader1.ReadToEndAsync();

        stream2.Seek(0, SeekOrigin.Begin);
        using var reader2 = new StreamReader(stream2);
        var content2 = await reader2.ReadToEndAsync();

        Assert.Contains("state_update", content1);
        Assert.Contains("state_update", content2);
    }

    [Fact]
    public async Task EmitAsync_DifferentExecutionIds_ShouldNotInterfere()
    {
        // Arrange
        using var stream1 = new MemoryStream();
        var httpContext1 = new DefaultHttpContext();
        httpContext1.Response.Body = stream1;

        using var stream2 = new MemoryStream();
        var httpContext2 = new DefaultHttpContext();
        httpContext2.Response.Body = stream2;

        _eventStream.AddSubscriber("exec-1", httpContext1.Response);
        _eventStream.AddSubscriber("exec-2", httpContext2.Response);

        // Act
        await _eventStream.EmitAsync("exec-1", WorkflowEvent.NodeStart("node-1", "TestNode"));
        await Task.Delay(100);

        // Assert - exec-2 should not receive exec-1's events
        stream1.Seek(0, SeekOrigin.Begin);
        using var reader1 = new StreamReader(stream1);
        var content1 = await reader1.ReadToEndAsync();

        stream2.Seek(0, SeekOrigin.Begin);
        using var reader2 = new StreamReader(stream2);
        var content2 = await reader2.ReadToEndAsync();

        Assert.Contains("node_start", content1);
        Assert.DoesNotContain("node_start", content2);
    }

    [Fact]
    public async Task EmitAsync_ErrorEvent_ShouldSendErrorData()
    {
        // Arrange
        using var stream = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;

        var executionId = "exec-1";
        _eventStream.AddSubscriber(executionId, httpContext.Response);

        var exception = new InvalidOperationException("Test error");
        var workflowEvent = WorkflowEvent.Error("node-1", exception);

        // Act
        await _eventStream.EmitAsync(executionId, workflowEvent);
        await Task.Delay(100);

        // Assert
        stream.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();

        Assert.Contains("error", content);
        Assert.Contains("Test error", content);
    }

    [Fact]
    public void RemoveSubscriber_ShouldCleanUpResources()
    {
        // Arrange
        using var stream = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;

        var executionId = "exec-1";
        var subscriberId = _eventStream.AddSubscriber(executionId, httpContext.Response);

        // Act
        _eventStream.RemoveSubscriber(executionId, subscriberId);

        // Assert - should not throw
    }

    [Fact]
    public async Task EmitAsync_NodeCompleteEvent_ShouldSendCompleteData()
    {
        // Arrange
        using var stream = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = stream;

        var executionId = "exec-1";
        _eventStream.AddSubscriber(executionId, httpContext.Response);

        var mockResult = new Mock<INodeResult>();
        mockResult.Setup(r => r.IsSuccess).Returns(true);
        mockResult.Setup(r => r.Output).Returns("test output");
        mockResult.Setup(r => r.ErrorMessage).Returns((string?)null);

        var workflowEvent = WorkflowEvent.NodeComplete("node-1", "TestNode", mockResult.Object);

        // Act
        await _eventStream.EmitAsync(executionId, workflowEvent);
        await Task.Delay(100);

        // Assert
        stream.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();

        Assert.Contains("node_complete", content);
        Assert.Contains("test output", content);
    }
}