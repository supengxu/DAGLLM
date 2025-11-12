using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Graph;

public class GraphValidatorTests
{
    private readonly GraphValidator _validator = new();

    [Fact]
    public void Validate_WithValidGraph_ShouldNotThrow()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1")),
            new("node2", "Node 2", new MockNode("node2", "Node 2"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2")
        };

        // Act & Assert
        _validator.Validate(nodes, edges, "node1");
    }

    [Fact]
    public void Validate_WithNullEntryNode_ShouldThrowMissingEntryPointException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>();

        // Act & Assert
        Should.Throw<MissingEntryPointException>(() =>
            _validator.Validate(nodes, edges, null!));
    }

    [Fact]
    public void Validate_WithEmptyEntryNode_ShouldThrowMissingEntryPointException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>();

        // Act & Assert
        Should.Throw<MissingEntryPointException>(() =>
            _validator.Validate(nodes, edges, ""));
    }

    [Fact]
    public void Validate_WithNonExistentEntryNode_ShouldThrowNodeNotFoundException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>();

        // Act & Assert
        Should.Throw<NodeNotFoundException>(() =>
            _validator.Validate(nodes, edges, "nonexistent"));
    }

    [Fact]
    public void Validate_WithSelfCycle_ShouldThrowCycleDetectedException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node1")
        };

        // Act & Assert
        Should.Throw<CycleDetectedException>(() =>
            _validator.Validate(nodes, edges, "node1"));
    }

    [Fact]
    public void Validate_WithTwoNodeCycle_ShouldThrowCycleDetectedException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1")),
            new("node2", "Node 2", new MockNode("node2", "Node 2"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2"),
            new HardEdge("node2", "node1")
        };

        // Act & Assert
        Should.Throw<CycleDetectedException>(() =>
            _validator.Validate(nodes, edges, "node1"));
    }

    [Fact]
    public void Validate_WithThreeNodeCycle_ShouldThrowCycleDetectedException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1")),
            new("node2", "Node 2", new MockNode("node2", "Node 2")),
            new("node3", "Node 3", new MockNode("node3", "Node 3"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2"),
            new HardEdge("node2", "node3"),
            new HardEdge("node3", "node1")
        };

        // Act & Assert
        Should.Throw<CycleDetectedException>(() =>
            _validator.Validate(nodes, edges, "node1"));
    }

    [Fact]
    public void Validate_WithUnreachableNode_ShouldThrowUnreachableNodesException()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1")),
            new("node2", "Node 2", new MockNode("node2", "Node 2")),
            new("node3", "Node 3", new MockNode("node3", "Node 3"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2")
        };

        // Act & Assert
        var ex = Should.Throw<UnreachableNodesException>(() =>
            _validator.Validate(nodes, edges, "node1"));

        ex.UnreachableNodeIds.ShouldContain("node3");
    }

    [Fact]
    public void Validate_WithConditionalEdge_ShouldValidateCorrectly()
    {
        // Arrange
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new MockNode("node1", "Node 1")),
            new("node2", "Node 2", new MockNode("node2", "Node 2"))
        };
        var edges = new List<EdgeDefinition>
        {
            new ConditionalEdge("node1", _ => "node2", new[] { "node2" })
        };

        // Act & Assert
        _validator.Validate(nodes, edges, "node1");
    }

    [Fact]
    public void CycleDetectedException_ShouldContainNodeIdAndPath()
    {
        // Arrange
        var cyclePath = new[] { "node1", "node2", "node1" };

        // Act
        var ex = new CycleDetectedException("node1", cyclePath);

        // Assert
        ex.NodeId.ShouldBe("node1");
        ex.CyclePath.ShouldBe(cyclePath);
        ex.Message.ShouldContain("node1");
        ex.Message.ShouldContain("Cycle path");
    }

    [Fact]
    public void MissingEntryPointException_ShouldHaveCorrectMessage()
    {
        // Act
        var ex = new MissingEntryPointException();

        // Assert
        ex.Message.ShouldContain("entry point");
    }

    [Fact]
    public void NodeNotFoundException_ShouldContainNodeId()
    {
        // Act
        var ex = new NodeNotFoundException("missing-node");

        // Assert
        ex.NodeId.ShouldBe("missing-node");
        ex.Message.ShouldContain("missing-node");
    }

    [Fact]
    public void UnreachableNodesException_ShouldContainNodeIds()
    {
        // Arrange
        var unreachable = new[] { "node2", "node3" };

        // Act
        var ex = new UnreachableNodesException(unreachable);

        // Assert
        ex.UnreachableNodeIds.ShouldBe(unreachable);
        ex.Message.ShouldContain("node2");
        ex.Message.ShouldContain("node3");
    }

    private class MockNode : Interfaces.INode
    {
        public string Id { get; }
        public string Name { get; }

        public MockNode(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public Task<Interfaces.INodeResult> ExecuteAsync(Interfaces.IState state, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Interfaces.INodeResult>(new MockNodeResult());
        }
    }

    private class MockNodeResult : Interfaces.INodeResult
    {
        public object? Output { get; } = null;
        public bool IsSuccess { get; } = true;
        public string? ErrorMessage { get; } = null;
    }
}
