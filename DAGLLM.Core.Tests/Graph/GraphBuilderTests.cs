using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;
using Moq;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests.Graph;

public class GraphBuilderTests
{
    private readonly GraphBuilder _builder = new();

    [Fact]
    public void AddNode_WithValidNode_ShouldAddNode()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Test Node");

        // Act
        var result = _builder.AddNode("node1", "Test Node", mockNode);

        // Assert
        result.ShouldBe(_builder);
    }

    [Fact]
    public void AddNode_WithNullNode_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            _builder.AddNode("node1", "Test Node", null!));
    }

    [Fact]
    public void AddNode_WithEmptyId_ShouldThrowArgumentException()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Test Node");

        // Act & Assert
        Should.Throw<ArgumentException>(() =>
            _builder.AddNode("", "Test Node", mockNode));
    }

    [Fact]
    public void AddNode_WithDuplicateId_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Test Node 1");
        var mockNode2 = CreateMockNode("node2", "Test Node 2");
        _builder.AddNode("node1", "Test Node 1", mockNode1);

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            _builder.AddNode("node1", "Test Node 2", mockNode2));
    }

    [Fact]
    public void AddEdge_WithValidHardEdge_ShouldAddEdge()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1");
        var mockNode2 = CreateMockNode("node2", "Node 2");
        _builder.AddNode("node1", "Node 1", mockNode1)
                .AddNode("node2", "Node 2", mockNode2);

        var edge = new HardEdge("node1", "node2");

        // Act
        var result = _builder.AddEdge(edge);

        // Assert
        result.ShouldBe(_builder);
    }

    [Fact]
    public void AddEdge_WithNullEdge_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            _builder.AddEdge(null!));
    }

    [Fact]
    public void AddEdge_WithNonExistentSourceNode_ShouldThrowNodeNotFoundException()
    {
        // Arrange
        var mockNode = CreateMockNode("node2", "Node 2");
        _builder.AddNode("node2", "Node 2", mockNode);
        var edge = new HardEdge("nonexistent", "node2");

        // Act & Assert
        Should.Throw<NodeNotFoundException>(() =>
            _builder.AddEdge(edge));
    }

    [Fact]
    public void AddEdge_WithNonExistentTargetNode_ShouldThrowNodeNotFoundException()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1");
        _builder.AddNode("node1", "Node 1", mockNode);
        var edge = new HardEdge("node1", "nonexistent");

        // Act & Assert
        Should.Throw<NodeNotFoundException>(() =>
            _builder.AddEdge(edge));
    }

    [Fact]
    public void SetEntry_WithValidNodeId_ShouldSetEntry()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1");
        _builder.AddNode("node1", "Node 1", mockNode);

        // Act
        var result = _builder.SetEntry("node1");

        // Assert
        result.ShouldBe(_builder);
    }

    [Fact]
    public void SetEntry_WithEmptyId_ShouldThrowArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() =>
            _builder.SetEntry(""));
    }

    [Fact]
    public void Build_WithValidGraph_ShouldReturnGraph()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1");
        var mockNode2 = CreateMockNode("node2", "Node 2");
        _builder.AddNode("node1", "Node 1", mockNode1)
                .AddNode("node2", "Node 2", mockNode2)
                .AddEdge(new HardEdge("node1", "node2"))
                .SetEntry("node1");

        // Act
        var graph = _builder.Build();

        // Assert
        graph.ShouldNotBeNull();
        graph.Nodes.Count.ShouldBe(2);
        graph.Edges.Count.ShouldBe(1);
        graph.EntryNode.ShouldNotBeNull();
    }

    [Fact]
    public void Build_WithoutEntryNode_ShouldThrowMissingEntryPointException()
    {
        // Arrange
        var mockNode = CreateMockNode("node1", "Node 1");
        _builder.AddNode("node1", "Node 1", mockNode);

        // Act & Assert
        Should.Throw<MissingEntryPointException>(() =>
            _builder.Build());
    }

    [Fact]
    public void Build_WithCycle_ShouldThrowCycleDetectedException()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1");
        var mockNode2 = CreateMockNode("node2", "Node 2");
        _builder.AddNode("node1", "Node 1", mockNode1)
                .AddNode("node2", "Node 2", mockNode2)
                .AddEdge(new HardEdge("node1", "node2"))
                .AddEdge(new HardEdge("node2", "node1"))
                .SetEntry("node1");

        // Act & Assert
        Should.Throw<CycleDetectedException>(() =>
            _builder.Build());
    }

    [Fact]
    public void Build_WithUnreachableNodes_ShouldThrowUnreachableNodesException()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1");
        var mockNode2 = CreateMockNode("node2", "Node 2");
        var mockNode3 = CreateMockNode("node3", "Node 3");
        _builder.AddNode("node1", "Node 1", mockNode1)
                .AddNode("node2", "Node 2", mockNode2)
                .AddNode("node3", "Node 3", mockNode3)
                .AddEdge(new HardEdge("node1", "node2"))
                .SetEntry("node1");

        // Act & Assert
        Should.Throw<UnreachableNodesException>(() =>
            _builder.Build());
    }

    [Fact]
    public void Build_WithConditionalEdge_ShouldBuildSuccessfully()
    {
        // Arrange
        var mockNode1 = CreateMockNode("node1", "Node 1");
        var mockNode2 = CreateMockNode("node2", "Node 2");
        var mockNode3 = CreateMockNode("node3", "Node 3");

        _builder.AddNode("node1", "Node 1", mockNode1)
                .AddNode("node2", "Node 2", mockNode2)
                .AddNode("node3", "Node 3", mockNode3)
                .AddEdge(new ConditionalEdge("node1", state => "node2", new[] { "node2" }))
                .AddEdge(new HardEdge("node2", "node3"))
                .SetEntry("node1");

        // Act
        var graph = _builder.Build();

        // Assert
        graph.ShouldNotBeNull();
        graph.Nodes.Count.ShouldBe(3);
        graph.Edges.Count.ShouldBe(2);
    }

    private static INode CreateMockNode(string id, string name)
    {
        var mock = new Mock<INode>();
        mock.Setup(n => n.Id).Returns(id);
        mock.Setup(n => n.Name).Returns(name);
        return mock.Object;
    }
}
