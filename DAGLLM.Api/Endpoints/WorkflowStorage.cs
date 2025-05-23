using System.Text.Json;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;

namespace DAGLLM.Api.Endpoints;

/// <summary>
/// In-memory storage for workflows.
/// </summary>
public class WorkflowStorage
{
    private readonly Dictionary<string, StoredWorkflow> _workflows = new();
    private readonly object _lock = new();

    public StoredWorkflow Add(WorkflowModel? model)
    {
        ArgumentNullException.ThrowIfNull(model);
        lock (_lock)
        {
            var id = model.Id ?? Guid.NewGuid().ToString();
            var stored = new StoredWorkflow(id, model.Name, model.Description, model.Nodes, model.Edges, model.EntryNodeId, DateTime.UtcNow);
            _workflows[id] = stored;
            return stored;
        }
    }

    public StoredWorkflow? Get(string id)
    {
        lock (_lock)
        {
            return _workflows.GetValueOrDefault(id);
        }
    }

    public IReadOnlyList<StoredWorkflow> GetAll()
    {
        lock (_lock)
        {
            return _workflows.Values.OrderByDescending(w => w.CreatedAt).ToList();
        }
    }

    public StoredWorkflow? Update(string id, WorkflowModel? model)
    {
        ArgumentNullException.ThrowIfNull(model);
        lock (_lock)
        {
            if (!_workflows.ContainsKey(id))
                return null;

            var stored = new StoredWorkflow(id, model.Name, model.Description, model.Nodes, model.Edges, model.EntryNodeId, _workflows[id].CreatedAt, DateTime.UtcNow);
            _workflows[id] = stored;
            return stored;
        }
    }

    public bool Delete(string id)
    {
        lock (_lock)
        {
            return _workflows.Remove(id);
        }
    }
}

public record StoredWorkflow(
    string Id,
    string Name,
    string? Description,
    List<NodeModel> Nodes,
    List<EdgeModel> Edges,
    string? EntryNodeId,
    DateTime CreatedAt,
    DateTime? UpdatedAt = null
);

public record WorkflowModel(
    string? Id,
    string Name,
    string? Description,
    List<NodeModel> Nodes,
    List<EdgeModel> Edges,
    string? EntryNodeId
);

public record NodeModel(
    string Id,
    string Name,
    string Type,
    Dictionary<string, object> Config
);

public record EdgeModel(
    string SourceId,
    string TargetId,
    string Type
);

public record ExecutionModel(
    string ExecutionId,
    string WorkflowId,
    string Status,
    string? Error,
    DateTime StartedAt,
    DateTime? CompletedAt
);

public record ExportModel(
    string Id,
    string Name,
    string? Description,
    List<NodeExportModel> Nodes,
    List<EdgeExportModel> Edges,
    string? EntryNodeId,
    string Version
);

public record NodeExportModel(
    string Id,
    string Type,
    string Data
);

public record EdgeExportModel(
    string Id,
    string Source,
    string Target,
    string Type,
    string? Label
);