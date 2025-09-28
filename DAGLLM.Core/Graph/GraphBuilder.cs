using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Graph;

public class GraphBuilder
{
    private readonly List<NodeDefinition> _nodes = new();
    private readonly List<EdgeDefinition> _edges = new();
    private string? _entryNodeId;

    public GraphBuilder AddNode(string id, string name, INode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Node ID cannot be empty", nameof(id));
            
        if (_nodes.Any(n => n.Id == id))
            throw new InvalidOperationException($"Node with ID '{id}' already exists");
            
        _nodes.Add(new NodeDefinition(id, name, node));
        return this;
    }

    public GraphBuilder AddEdge(EdgeDefinition edge)
    {
        ArgumentNullException.ThrowIfNull(edge);

        if (!_nodes.Any(n => n.Id == edge.SourceId))
            throw new NodeNotFoundException(edge.SourceId);

        if (edge is HardEdge hardEdge)
        {
            if (!_nodes.Any(n => n.Id == hardEdge.TargetId))
                throw new NodeNotFoundException(hardEdge.TargetId);
        }
        else if (edge is ConditionalEdge conditionalEdge)
        {
            foreach (var targetId in conditionalEdge.PossibleTargets)
            {
                if (!_nodes.Any(n => n.Id == targetId))
                    throw new NodeNotFoundException(targetId);
            }
        }

        _edges.Add(edge);
        return this;
    }

    public GraphBuilder SetEntry(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId))
            throw new ArgumentException("Entry node ID cannot be empty", nameof(nodeId));
            
        _entryNodeId = nodeId;
        return this;
    }

    public IGraph Build()
    {
        var validator = new GraphValidator();
        validator.Validate(_nodes, _edges, _entryNodeId);

        var nodeInstances = _nodes.Select(n => n.Node).ToList();
        var edgeInstances = _edges.Select(e => CreateEdge(e)).ToList();

        var entryNode = _nodes.FirstOrDefault(n => n.Id == _entryNodeId)?.Node;

        return new Graph(nodeInstances, edgeInstances, entryNode);
    }

    private IEdge CreateEdge(EdgeDefinition edgeDef)
    {
        return edgeDef switch
        {
            HardEdge he => new Edge(he.SourceId, he.TargetId, EdgeType.HardEdge),
            ConditionalEdge ce => new ConditionalEdgeImpl(ce.SourceId, ce.Router, ce.PossibleTargets, EdgeType.ConditionalEdge),
            _ => throw new InvalidOperationException($"Unknown edge type: {edgeDef.GetType().Name}")
        };
    }

    private class Edge : IEdge
    {
        public string SourceId { get; }
        public string TargetId { get; }
        public EdgeType Type { get; }

        public Edge(string sourceId, string targetId, EdgeType type)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Type = type;
        }
    }

    private class ConditionalEdgeImpl : IConditionalEdge
    {
        public string SourceId { get; }
        public string TargetId { get; }
        public EdgeType Type { get; }
        public Func<IState, string> Router { get; }
        public IReadOnlyList<string> PossibleTargets { get; }

        public ConditionalEdgeImpl(string sourceId, Func<IState, string> router, IReadOnlyList<string> possibleTargets, EdgeType type)
        {
            SourceId = sourceId;
            TargetId = string.Empty;
            Type = type;
            Router = router;
            PossibleTargets = possibleTargets;
        }

        public string EvaluateTarget(IState state) => Router(state);
    }

    private class Graph : IGraph
    {
        public IReadOnlyCollection<INode> Nodes { get; }
        public IReadOnlyCollection<IEdge> Edges { get; }
        public INode? EntryNode { get; }

        public Graph(IReadOnlyList<INode> nodes, IReadOnlyList<IEdge> edges, INode? entryNode)
        {
            Nodes = nodes;
            Edges = edges;
            EntryNode = entryNode;
        }
    }
}