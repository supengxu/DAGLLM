using DAGLLM.Core.Interfaces;
using DAGLLM.Core.State;

namespace DAGLLM.Core.Graph;

public class GraphValidator
{
    public void Validate(IReadOnlyList<NodeDefinition> nodes, IReadOnlyList<EdgeDefinition> edges, string? entryNodeId)
    {
        ValidateEntryPoint(nodes, entryNodeId);
        ValidateNoCycles(nodes, edges, entryNodeId);
        ValidateReachable(nodes, edges, entryNodeId);
    }

    private void ValidateEntryPoint(IReadOnlyList<NodeDefinition> nodes, string? entryNodeId)
    {
        if (string.IsNullOrEmpty(entryNodeId))
            throw new MissingEntryPointException();

        if (!nodes.Any(n => n.Id == entryNodeId))
            throw new NodeNotFoundException(entryNodeId);
    }

    private void ValidateNoCycles(IReadOnlyList<NodeDefinition> nodes, IReadOnlyList<EdgeDefinition> edges, string? entryNodeId)
    {
        var adjacencyList = BuildAdjacencyList(edges);
        var visited = new HashSet<string>();
        var recursionStack = new HashSet<string>();
        var path = new List<string>();

        void DFS(string nodeId, List<string> currentPath)
        {
            visited.Add(nodeId);
            recursionStack.Add(nodeId);
            currentPath.Add(nodeId);

            if (adjacencyList.TryGetValue(nodeId, out var targets))
            {
                foreach (var targetId in targets)
                {
                    if (!visited.Contains(targetId))
                    {
                        DFS(targetId, currentPath);
                    }
                    else if (recursionStack.Contains(targetId))
                    {
                        var cyclePath = currentPath.Skip(currentPath.IndexOf(targetId)).ToList();
                        cyclePath.Add(targetId);
                        throw new CycleDetectedException(targetId, cyclePath);
                    }
                }
            }

            currentPath.RemoveAt(currentPath.Count - 1);
            recursionStack.Remove(nodeId);
        }

        DFS(entryNodeId!, path);
    }

    private void ValidateReachable(IReadOnlyList<NodeDefinition> nodes, IReadOnlyList<EdgeDefinition> edges, string? entryNodeId)
    {
        var adjacencyList = BuildAdjacencyList(edges);
        var reachable = new HashSet<string>();
        var queue = new Queue<string>();
        
        queue.Enqueue(entryNodeId!);
        reachable.Add(entryNodeId!);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (adjacencyList.TryGetValue(current, out var targets))
            {
                foreach (var target in targets)
                {
                    if (reachable.Add(target))
                        queue.Enqueue(target);
                }
            }
        }

        var unreachable = nodes.Where(n => !reachable.Contains(n.Id)).Select(n => n.Id).ToList();
        if (unreachable.Count > 0)
            throw new UnreachableNodesException(unreachable);
    }

    private Dictionary<string, List<string>> BuildAdjacencyList(IReadOnlyList<EdgeDefinition> edges)
    {
        var adjacencyList = new Dictionary<string, List<string>>();
        
        foreach (var edge in edges)
        {
            if (!adjacencyList.TryGetValue(edge.SourceId, out var targets))
            {
                targets = new List<string>();
                adjacencyList[edge.SourceId] = targets;
            }
            
            if (edge is ConditionalEdge conditionalEdge)
            {
                targets.AddRange(conditionalEdge.PossibleTargets);
            }
            else
            {
                if (!string.IsNullOrEmpty(edge.TargetId))
                    targets.Add(edge.TargetId);
            }
        }

        return adjacencyList;
    }
}
