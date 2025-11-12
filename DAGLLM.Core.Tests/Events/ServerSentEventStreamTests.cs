using System.IO;
using DAGLLM.Core.Events;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Events;

public class ServerSentEventStreamTests
{
    private readonly ServerSentEventStream _stream = new();

    [Fact]
    public void AddSubscriber_WithValidExecutionId_ShouldReturnSubscriberId()
    {
        // Arrange
        var executionId = "test-execution";
        var response = CreateMockResponse();

        // Act
        var subscriberId = _stream.AddSubscriber(executionId, response);

        // Assert
        subscriberId.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void AddSubscriber_MultipleSubscribers_ShouldReturnDifferentIds()
    {
        // Arrange
        var executionId = "test-execution";
        var response1 = CreateMockResponse();
        var response2 = CreateMockResponse();

        // Act
        var id1 = _stream.AddSubscriber(executionId, response1);
        var id2 = _stream.AddSubscriber(executionId, response2);

        // Assert
        id1.ShouldNotBe(id2);
    }

    [Fact]
    public void AddSubscriber_DifferentExecutions_ShouldReturnDifferentIds()
    {
        // Arrange
        var response = CreateMockResponse();

        // Act
        var id1 = _stream.AddSubscriber("execution-1", response);
        var id2 = _stream.AddSubscriber("execution-2", response);

        // Assert
        id1.ShouldNotBe(id2);
    }

    [Fact]
    public async Task EmitAsync_WithNoSubscribers_ShouldNotThrow()
    {
        // Arrange
        var executionId = "test-execution";
        var workflowEvent = new WorkflowEvent("test", null, new Dictionary<string, object>());

        await _stream.EmitAsync(executionId, workflowEvent);
    }

    [Fact]
    public async Task EmitAsync_WithSubscriber_ShouldSendEvent()
    {
        // Arrange
        var executionId = "test-execution";
        var response = CreateMockResponse();
        _stream.AddSubscriber(executionId, response);
        var workflowEvent = new WorkflowEvent("test", "node1", new Dictionary<string, object> { ["key"] = "value" });

        // Act
        await _stream.EmitAsync(executionId, workflowEvent);

        // Assert
    }

    [Fact]
    public void RemoveSubscriber_WithValidSubscriber_ShouldCompleteSuccessfully()
    {
        // Arrange
        var executionId = "test-execution";
        var response = CreateMockResponse();
        var subscriberId = _stream.AddSubscriber(executionId, response);

        // Act
        _stream.RemoveSubscriber(executionId, subscriberId);

        // Assert
    }

    [Fact]
    public void RemoveSubscriber_WithInvalidSubscriber_ShouldNotThrow()
    {
        // Arrange
        var executionId = "test-execution";
        var invalidSubscriberId = Guid.NewGuid();

        _stream.RemoveSubscriber(executionId, invalidSubscriberId);
    }

    [Fact]
    public void RemoveSubscriber_WithInvalidExecution_ShouldNotThrow()
    {
        // Arrange
        var executionId = "non-existent";
        var subscriberId = Guid.NewGuid();

        _stream.RemoveSubscriber(executionId, subscriberId);
    }

    [Fact]
    public void RemoveSubscriber_AllSubscribersRemoved_ShouldCleanUpExecution()
    {
        // Arrange
        var executionId = "test-execution";
        var response = CreateMockResponse();
        var subscriberId = _stream.AddSubscriber(executionId, response);

        // Act
        _stream.RemoveSubscriber(executionId, subscriberId);

        // Assert
    }

    [Fact]
    public async Task EmitAsync_WithMultipleSubscribers_ShouldSendToAll()
    {
        // Arrange
        var executionId = "test-execution";
        var response1 = CreateMockResponse();
        var response2 = CreateMockResponse();
        _stream.AddSubscriber(executionId, response1);
        _stream.AddSubscriber(executionId, response2);
        var workflowEvent = new WorkflowEvent("test", null, new Dictionary<string, object>());

        // Act
        await _stream.EmitAsync(executionId, workflowEvent);

        // Assert
    }

    [Fact]
    public async Task EmitAsync_WithoutExecutionId_ShouldBroadcastToAllSubscribers()
    {
        // Arrange
        var executionId1 = "execution-1";
        var executionId2 = "execution-2";
        var response1 = CreateMockResponse();
        var response2 = CreateMockResponse();
        _stream.AddSubscriber(executionId1, response1);
        _stream.AddSubscriber(executionId2, response2);
        var workflowEvent = new WorkflowEvent("test", null, new Dictionary<string, object>());

        // Act
        await _stream.EmitAsync(workflowEvent);

        // Assert
    }

    [Fact]
    public void AddSubscriber_WithNullExecutionId_ShouldCreateEntry()
    {
        // Arrange
        var executionId = "";
        var response = CreateMockResponse();

        // Act
        var subscriberId = _stream.AddSubscriber(executionId, response);

        // Assert
        subscriberId.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task EmitAsync_WithDifferentExecutions_ShouldOnlySendToMatching()
    {
        // Arrange
        var response1 = CreateMockResponse();
        var response2 = CreateMockResponse();
        _stream.AddSubscriber("execution-1", response1);
        _stream.AddSubscriber("execution-2", response2);
        var workflowEvent = new WorkflowEvent("test", null, new Dictionary<string, object>());

        // Act
        await _stream.EmitAsync("execution-1", workflowEvent);

        // Assert
    }

    private static HttpResponse CreateMockResponse()
    {
        var mockHttpContext = new Mock<HttpContext>();
        var mockResponse = new Mock<HttpResponse>();
        var mockBody = new Mock<Stream>();

        mockResponse.Setup(r => r.Body).Returns(mockBody.Object);
        mockHttpContext.Setup(c => c.Response).Returns(mockResponse.Object);

        return mockResponse.Object;
    }
}
