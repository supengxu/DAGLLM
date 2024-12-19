using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Tests.Graph;

public class SimpleNode : INode
{
    public string Id { get; }
    public string Name { get; }

    public SimpleNode(string id, string name)
    {
        Id = id;
        Name = name;
    }

    public Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<INodeResult>(new NodeResult(true, null, null));
    }
}

public record NodeResult(bool IsSuccess, object? Output, string? ErrorMessage) : INodeResult;

public class GraphBuilderTests
{
    [Fact]
    public void AddNode_WithValidNode_ShouldAddToGraph()
    {
        var builder = new GraphBuilder();
        var node = new SimpleNode("node1", "Node 1");

        builder.AddNode("node1", "Node 1", node);

        var graph = builder.SetEntry("node1").Build();
        Assert.Single(graph.Nodes);
    }

    [Fact]
    public void AddNode_WithDuplicateId_ShouldThrow()
    {
        var builder = new GraphBuilder();
        var node1 = new SimpleNode("node1", "Node 1");
        var node2 = new SimpleNode("node1", "Node 1 Duplicate");

        builder.AddNode("node1", "Node 1", node1);

        Assert.Throws<InvalidOperationException>(() => builder.AddNode("node1", "Node 1 Duplicate", node2));
    }

    [Fact]
    public void AddNode_WithEmptyId_ShouldThrow()
    {
        var builder = new GraphBuilder();
        var node = new SimpleNode("node1", "Node 1");

        Assert.Throws<ArgumentException>(() => builder.AddNode("", "Node 1", node));
    }

    [Fact]
    public void AddEdge_WithValidHardEdge_ShouldAddToGraph()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));
        builder.AddNode("node2", "Node 2", new SimpleNode("node2", "Node 2"));

        builder.AddEdge(new HardEdge("node1", "node2"));

        var graph = builder.SetEntry("node1").Build();
        Assert.Single(graph.Edges);
    }

    [Fact]
    public void AddEdge_WithSourceNotFound_ShouldThrow()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));

        Assert.Throws<NodeNotFoundException>(() => builder.AddEdge(new HardEdge("nonexistent", "node1")));
    }

    [Fact]
    public void AddEdge_WithTargetNotFound_ShouldThrow()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));

        Assert.Throws<NodeNotFoundException>(() => builder.AddEdge(new HardEdge("node1", "nonexistent")));
    }

    [Fact]
    public void SetEntry_WithValidNode_ShouldSetEntry()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));
        builder.AddNode("node2", "Node 2", new SimpleNode("node2", "Node 2"));
        builder.AddEdge(new HardEdge("node1", "node2"));
        builder.SetEntry("node1");
        
        var graph = builder.Build();

        Assert.NotNull(graph.EntryNode);
        Assert.Equal("node1", graph.EntryNode!.Id);
    }

    [Fact]
    public void SetEntry_WithEmptyId_ShouldThrow()
    {
        var builder = new GraphBuilder();

        Assert.Throws<ArgumentException>(() => builder.SetEntry(""));
    }

    [Fact]
    public void Build_WithoutEntry_ShouldThrowMissingEntryPointException()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));

        Assert.Throws<MissingEntryPointException>(() => builder.Build());
    }

    [Fact]
    public void Build_WithValidGraph_ShouldReturnGraph()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));
        builder.AddNode("node2", "Node 2", new SimpleNode("node2", "Node 2"));
        builder.AddNode("node3", "Node 3", new SimpleNode("node3", "Node 3"));
        builder.AddEdge(new HardEdge("node1", "node2"));
        builder.AddEdge(new HardEdge("node2", "node3"));
        builder.SetEntry("node1");

        var graph = builder.Build();

        Assert.Equal(3, graph.Nodes.Count);
        Assert.Equal(2, graph.Edges.Count);
        Assert.Equal("node1", graph.EntryNode!.Id);
    }

    [Fact]
    public void AddEdge_WithConditionalEdge_ShouldWork()
    {
        var builder = new GraphBuilder();
        builder.AddNode("node1", "Node 1", new SimpleNode("node1", "Node 1"));
        builder.AddNode("node2", "Node 2", new SimpleNode("node2", "Node 2"));
        builder.AddNode("node3", "Node 3", new SimpleNode("node3", "Node 3"));

        builder.AddEdge(new HardEdge("node1", "node2"));
        builder.AddEdge(new ConditionalEdge("node1", state => "node3"));
        builder.SetEntry("node1");

        var graph = builder.Build();
        Assert.Equal(2, graph.Edges.Count);
    }
}

public class GraphValidatorTests
{
    [Fact]
    public void Validate_WithNoEntry_ShouldThrowMissingEntryPointException()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>();

        Assert.Throws<MissingEntryPointException>(() => validator.Validate(nodes, edges, null));
        Assert.Throws<MissingEntryPointException>(() => validator.Validate(nodes, edges, ""));
    }

    [Fact]
    public void Validate_WithInvalidEntryNode_ShouldThrowNodeNotFoundException()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>();

        Assert.Throws<NodeNotFoundException>(() => validator.Validate(nodes, edges, "nonexistent"));
    }

    [Fact]
    public void Validate_WithCycle_ShouldThrowCycleDetectedException()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1")),
            new("node2", "Node 2", new SimpleNode("node2", "Node 2")),
            new("node3", "Node 3", new SimpleNode("node3", "Node 3"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2"),
            new HardEdge("node2", "node3"),
            new HardEdge("node3", "node1")
        };

        Assert.Throws<CycleDetectedException>(() => validator.Validate(nodes, edges, "node1"));
    }

    [Fact]
    public void Validate_WithSelfLoop_ShouldThrowCycleDetectedException()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node1")
        };

        var ex = Assert.Throws<CycleDetectedException>(() => validator.Validate(nodes, edges, "node1"));
        Assert.Contains("node1", ex.CyclePath);
    }

    [Fact]
    public void Validate_WithUnreachableNodes_ShouldThrowUnreachableNodesException()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1")),
            new("node2", "Node 2", new SimpleNode("node2", "Node 2")),
            new("node3", "Node 3", new SimpleNode("node3", "Node 3"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2")
        };

        var ex = Assert.Throws<UnreachableNodesException>(() => validator.Validate(nodes, edges, "node1"));
        Assert.Contains("node3", ex.UnreachableNodeIds);
    }

    [Fact]
    public void Validate_WithValidGraph_ShouldNotThrow()
    {
        var validator = new GraphValidator();
        var nodes = new List<NodeDefinition>
        {
            new("node1", "Node 1", new SimpleNode("node1", "Node 1")),
            new("node2", "Node 2", new SimpleNode("node2", "Node 2")),
            new("node3", "Node 3", new SimpleNode("node3", "Node 3"))
        };
        var edges = new List<EdgeDefinition>
        {
            new HardEdge("node1", "node2"),
            new HardEdge("node2", "node3")
        };

        validator.Validate(nodes, edges, "node1");
    }
}

public class ExceptionTests
{
    [Fact]
    public void CycleDetectedException_ShouldHaveCorrectMessage()
    {
        var ex = new CycleDetectedException("node2", new[] { "node1", "node2", "node3" });
        
        Assert.Contains("node2", ex.Message);
        Assert.Equal("node2", ex.NodeId);
        Assert.Equal(3, ex.CyclePath.Count);
    }

    [Fact]
    public void MissingEntryPointException_ShouldHaveCorrectMessage()
    {
        var ex = new MissingEntryPointException();
        
        Assert.Contains("entry point", ex.Message);
    }

    [Fact]
    public void NodeNotFoundException_ShouldHaveCorrectMessage()
    {
        var ex = new NodeNotFoundException("node1");
        
        Assert.Contains("node1", ex.Message);
        Assert.Equal("node1", ex.NodeId);
    }

    [Fact]
    public void UnreachableNodesException_ShouldHaveCorrectMessage()
    {
        var ex = new UnreachableNodesException(new[] { "node1", "node2" });
        
        Assert.Contains("node1", ex.Message);
        Assert.Contains("node2", ex.Message);
        Assert.Equal(2, ex.UnreachableNodeIds.Count);
    }
}