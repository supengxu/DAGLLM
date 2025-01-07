using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.Executor;

public class WorkflowExecutor : IExecutor
{
    private readonly ICheckpointer? _checkpointer;
    private readonly IEventStream? _eventStream;
    private readonly string? _workflowId;

    public WorkflowExecutor(
        ICheckpointer? checkpointer = null,
        IEventStream? eventStream = null,
        string? workflowId = null)
    {
        _checkpointer = checkpointer;
        _eventStream = eventStream;
        _workflowId = workflowId ?? Guid.NewGuid().ToString();
    }

    public async Task<IState> ExecuteAsync(
        IGraph graph,
        IState state,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(state);

        if (graph.EntryNode is null)
            throw new InvalidOperationException("Graph has no entry node");

        state.Status = WorkflowStatus.Running;
        var currentNode = graph.EntryNode;
        var nodeLookup = graph.Nodes.ToDictionary(n => n.Id);

        try
        {
            while (currentNode is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await EmitEventAsync(
                    WorkflowEvent.NodeStart(currentNode.Id, currentNode.Name),
                    cancellationToken);

                INodeResult result;
                try
                {
                    result = await currentNode.ExecuteAsync(state, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    await EmitEventAsync(
                        WorkflowEvent.Error(currentNode.Id, ex),
                        cancellationToken);

                    state.Status = WorkflowStatus.Failed;
                    state.Error = ex;
                    await SaveCheckpointAsync(state, cancellationToken);
                    return state;
                }

                await EmitEventAsync(
                    WorkflowEvent.NodeComplete(currentNode.Id, currentNode.Name, result),
                    cancellationToken);

                if (!result.IsSuccess)
                {
                    state.Status = WorkflowStatus.Failed;
                    state.Error = new Exception(result.ErrorMessage ?? "Node execution failed");
                    await SaveCheckpointAsync(state, cancellationToken);
                    return state;
                }

                if (result.Output is IDictionary<string, object> outputDict)
                {
                    foreach (var kvp in outputDict)
                    {
                        state.Context[kvp.Key] = kvp.Value!;
                    }
                    await EmitEventAsync(
                        WorkflowEvent.StateUpdate(currentNode.Id, outputDict),
                        cancellationToken);
                }

                await SaveCheckpointAsync(state, cancellationToken);

                var nextNodeId = GetNextNodeId(graph, currentNode.Id, state);
                currentNode = nextNodeId is not null && nodeLookup.TryGetValue(nextNodeId, out var nextNode)
                    ? nextNode
                    : null;
            }

            state.Status = WorkflowStatus.Completed;
            await SaveCheckpointAsync(state, cancellationToken);
            return state;
        }
        catch (OperationCanceledException)
        {
            state.Status = WorkflowStatus.Cancelled;
            await SaveCheckpointAsync(state, cancellationToken);
            throw;
        }
    }

    private string? GetNextNodeId(IGraph graph, string currentNodeId, IState state)
    {
        var edges = graph.Edges.Where(e => e.SourceId == currentNodeId).ToList();

        foreach (var edge in edges)
        {
            if (edge.Type == EdgeType.HardEdge)
            {
                return edge.TargetId;
            }

            if (edge.Type == EdgeType.ConditionalEdge && edge is IConditionalEdge conditionalEdge)
            {
                return conditionalEdge.EvaluateTarget(state);
            }
        }

        return null;
    }

    private async Task SaveCheckpointAsync(IState state, CancellationToken cancellationToken)
    {
        if (_checkpointer is not null && _workflowId is not null)
        {
            await _checkpointer.SaveAsync(_workflowId, state, cancellationToken);
        }
    }

    private async Task EmitEventAsync(IWorkflowEvent workflowEvent, CancellationToken cancellationToken)
    {
        if (_eventStream is not null)
        {
            await _eventStream.EmitAsync(workflowEvent, cancellationToken);
        }
    }
}