using DAGLLM.Core.Executor;
using DAGLLM.Core.Interfaces;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Events;

public class WorkflowEventTests
{
    [Fact]
    public void Constructor_WithValidEventType_ShouldCreateEvent()
    {
        // Arrange
        var eventType = "test_event";

        // Act
        var workflowEvent = new WorkflowEvent(eventType);

        // Assert
        workflowEvent.EventType.ShouldBe(eventType);
        workflowEvent.NodeId.ShouldBeNull();
        workflowEvent.Data.ShouldNotBeNull();
    }

    [Fact]
    public void Constructor_WithNullEventType_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new WorkflowEvent(null!));
    }

    [Fact]
    public void Constructor_WithNodeId_ShouldSetNodeId()
    {
        // Arrange
        var eventType = "test_event";
        var nodeId = "node1";

        // Act
        var workflowEvent = new WorkflowEvent(eventType, nodeId);

        // Assert
        workflowEvent.NodeId.ShouldBe(nodeId);
    }

    [Fact]
    public void Constructor_WithData_ShouldSetData()
    {
        // Arrange
        var eventType = "test_event";
        var data = new Dictionary<string, object> { ["key"] = "value" };

        // Act
        var workflowEvent = new WorkflowEvent(eventType, null, data);

        // Assert
        workflowEvent.Data["key"].ShouldBe("value");
    }

    [Fact]
    public void Constructor_WithNullData_ShouldCreateEmptyData()
    {
        // Arrange
        var eventType = "test_event";

        // Act
        var workflowEvent = new WorkflowEvent(eventType, null, null);

        // Assert
        workflowEvent.Data.ShouldNotBeNull();
        workflowEvent.Data.Count.ShouldBe(0);
    }

    [Fact]
    public void Constructor_ShouldSetTimestamp()
    {
        // Arrange
        var before = DateTime.UtcNow.AddSeconds(-1);

        // Act
        var workflowEvent = new WorkflowEvent("test");
        var after = DateTime.UtcNow.AddSeconds(1);

        // Assert
        workflowEvent.Timestamp.ShouldBeGreaterThanOrEqualTo(before);
        workflowEvent.Timestamp.ShouldBeLessThanOrEqualTo(after);
    }

    [Fact]
    public void NodeStart_WithValidNodeIdAndName_ShouldCreateNodeStartEvent()
    {
        // Arrange
        var nodeId = "node1";
        var nodeName = "Test Node";

        // Act
        var workflowEvent = WorkflowEvent.NodeStart(nodeId, nodeName);

        // Assert
        workflowEvent.EventType.ShouldBe("node_start");
        workflowEvent.NodeId.ShouldBe(nodeId);
        workflowEvent.Data["node_name"].ShouldBe(nodeName);
    }

    [Fact]
    public void NodeStart_WithNullNodeId_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => WorkflowEvent.NodeStart(null!, "name"));
    }

    [Fact]
    public void NodeStart_WithNullNodeName_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => WorkflowEvent.NodeStart("id", null!));
    }

    [Fact]
    public void NodeComplete_WithValidParameters_ShouldCreateNodeCompleteEvent()
    {
        // Arrange
        var nodeId = "node1";
        var nodeName = "Test Node";
        var mockResult = CreateMockResult(true, "output", null);

        // Act
        var workflowEvent = WorkflowEvent.NodeComplete(nodeId, nodeName, mockResult);

        // Assert
        workflowEvent.EventType.ShouldBe("node_complete");
        workflowEvent.NodeId.ShouldBe(nodeId);
        workflowEvent.Data["node_name"].ShouldBe(nodeName);
        workflowEvent.Data["success"].ShouldBe(true);
    }

    [Fact]
    public void NodeComplete_WithFailedResult_ShouldSetSuccessToFalse()
    {
        // Arrange
        var nodeId = "node1";
        var nodeName = "Test Node";
        var mockResult = CreateMockResult(false, null, "error message");

        // Act
        var workflowEvent = WorkflowEvent.NodeComplete(nodeId, nodeName, mockResult);

        // Assert
        workflowEvent.Data["success"].ShouldBe(false);
    }

    [Fact]
    public void NodeComplete_WithNullNodeId_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            WorkflowEvent.NodeComplete(null!, "name", CreateMockResult(true, null, null)));
    }

    [Fact]
    public void NodeComplete_WithNullNodeName_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            WorkflowEvent.NodeComplete("id", null!, CreateMockResult(true, null, null)));
    }

    [Fact]
    public void NodeComplete_WithNullResult_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            WorkflowEvent.NodeComplete("id", "name", null!));
    }

    [Fact]
    public void StateUpdate_WithNoParameters_ShouldCreateStateUpdateEvent()
    {
        // Act
        var workflowEvent = WorkflowEvent.StateUpdate();

        // Assert
        workflowEvent.EventType.ShouldBe("state_update");
        workflowEvent.NodeId.ShouldBeNull();
    }

    [Fact]
    public void StateUpdate_WithNodeId_ShouldSetNodeId()
    {
        // Arrange
        var nodeId = "node1";

        // Act
        var workflowEvent = WorkflowEvent.StateUpdate(nodeId);

        // Assert
        workflowEvent.NodeId.ShouldBe(nodeId);
    }

    [Fact]
    public void StateUpdate_WithData_ShouldSetData()
    {
        // Arrange
        var data = new Dictionary<string, object> { ["key"] = "value" };

        // Act
        var workflowEvent = WorkflowEvent.StateUpdate(null, data);

        // Assert
        workflowEvent.Data["key"].ShouldBe("value");
    }

    [Fact]
    public void Error_WithValidException_ShouldCreateErrorEvent()
    {
        // Arrange
        var exception = new InvalidOperationException("Test error");

        // Act
        var workflowEvent = WorkflowEvent.Error("node1", exception);

        // Assert
        workflowEvent.EventType.ShouldBe("error");
        workflowEvent.NodeId.ShouldBe("node1");
        workflowEvent.Data["exception_type"].ShouldBe("InvalidOperationException");
        workflowEvent.Data["message"].ShouldBe("Test error");
    }

    [Fact]
    public void Error_WithNullNodeId_ShouldCreateErrorEventWithNullNodeId()
    {
        // Arrange
        var exception = new InvalidOperationException("Test error");

        // Act
        var workflowEvent = WorkflowEvent.Error(null, exception);

        // Assert
        workflowEvent.NodeId.ShouldBeNull();
    }

    [Fact]
    public void Error_WithNullException_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => WorkflowEvent.Error("node1", null!));
    }

    [Fact]
    public void Error_WithDifferentExceptionTypes_ShouldCaptureCorrectTypeName()
    {
        // Arrange
        var argumentException = new ArgumentException("arg error");
        var nullException = new NullReferenceException("null error");

        // Act
        var event1 = WorkflowEvent.Error(null, argumentException);
        var event2 = WorkflowEvent.Error(null, nullException);

        // Assert
        event1.Data["exception_type"].ShouldBe("ArgumentException");
        event2.Data["exception_type"].ShouldBe("NullReferenceException");
    }

    [Fact]
    public void Error_WithExceptionContainingStackTrace_ShouldCaptureStackTrace()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Test");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var workflowEvent = WorkflowEvent.Error(null, exception);

        // Assert
        workflowEvent.Data["stack_trace"].ShouldNotBeNull();
    }

    private static INodeResult CreateMockResult(bool isSuccess, string? output, string? errorMessage)
    {
        var mock = new Mock<INodeResult>();
        mock.Setup(r => r.IsSuccess).Returns(isSuccess);
        mock.Setup(r => r.Output).Returns(output);
        mock.Setup(r => r.ErrorMessage).Returns(errorMessage);
        return mock.Object;
    }
}
