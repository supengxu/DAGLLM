using System.Text.Json;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;
using Microsoft.AspNetCore.Mvc;

namespace DAGLLM.Api.Endpoints;

public static class WorkflowController
{
    public static void MapWorkflowEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/workflows").WithTags("Workflows");

        group.MapPost("", CreateWorkflow);
        group.MapGet("", ListWorkflows);
        group.MapGet("/{id}", GetWorkflow);
        group.MapPut("/{id}", UpdateWorkflow);
        group.MapDelete("/{id}", DeleteWorkflow);

        group.MapPost("/{id}/execute", ExecuteWorkflow);
        group.MapGet("/{id}/stream", StreamWorkflow);

        group.MapGet("/{id}/export", ExportWorkflow);
        group.MapPost("/import", ImportWorkflow);
    }

    private static IResult CreateWorkflow([FromBody] WorkflowModel model, WorkflowStorage storage)
    {
        if (string.IsNullOrEmpty(model.Name))
            return Results.BadRequest("Name is required");

        var stored = storage.Add(model);
        return Results.Created($"/workflows/{stored.Id}", new { id = stored.Id, name = stored.Name });
    }

    private static IResult ListWorkflows(WorkflowStorage storage)
    {
        var workflows = storage.GetAll().Select(w => new
        {
            w.Id,
            w.Name,
            w.Description,
            w.EntryNodeId,
            nodeCount = w.Nodes.Count,
            w.CreatedAt,
            w.UpdatedAt
        });
        return Results.Ok(workflows);
    }

    private static IResult GetWorkflow(string id, WorkflowStorage storage)
    {
        var workflow = storage.Get(id);
        if (workflow is null)
            return Results.NotFound(new { error = "Workflow not found" });

        return Results.Ok(new
        {
            workflow.Id,
            workflow.Name,
            workflow.Description,
            workflow.Nodes,
            workflow.Edges,
            workflow.EntryNodeId,
            workflow.CreatedAt,
            workflow.UpdatedAt
        });
    }

    private static IResult UpdateWorkflow(string id, [FromBody] WorkflowModel model, WorkflowStorage storage)
    {
        var updated = storage.Update(id, model with { Id = id });
        if (updated is null)
            return Results.NotFound(new { error = "Workflow not found" });

        return Results.Ok(new { id = updated.Id, name = updated.Name, updatedAt = updated.UpdatedAt });
    }

    private static IResult DeleteWorkflow(string id, WorkflowStorage storage)
    {
        if (!storage.Delete(id))
            return Results.NotFound(new { error = "Workflow not found" });

        return Results.NoContent();
    }

    private static IResult ExecuteWorkflow(string id, [FromBody] ExecuteRequest? request, WorkflowStorage storage, IServiceProvider services)
    {
        var workflow = storage.Get(id);
        if (workflow is null)
            return Results.NotFound(new { error = "Workflow not found" });

        var executionId = Guid.NewGuid().ToString();

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = services.CreateScope();
                var executor = scope.ServiceProvider.GetRequiredService<IExecutor>();
                var eventStream = scope.ServiceProvider.GetRequiredService<IEventStream>();

                var graph = BuildGraph(workflow, scope.ServiceProvider);
                var state = WorkflowState.Initial.WithInput(request?.Input ?? "");

                await executor.ExecuteAsync(graph, state);
            }
            catch
            {
            }
        });

        return Results.Accepted(null, new { executionId, workflowId = id, status = "started" });
    }

    private static async Task StreamWorkflow(string id, HttpContext context, WorkflowStorage storage, IServiceProvider services)
    {
        var workflow = storage.Get(id);
        if (workflow is null)
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsync("Workflow not found");
            return;
        }

        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Connection = "keep-alive";

        await context.Response.WriteAsync(": connected\n\n");

        try
        {
            using var scope = services.CreateScope();
            var executor = scope.ServiceProvider.GetRequiredService<IExecutor>();
            var eventStream = new SseEventStream(context);

            var graph = BuildGraph(workflow, scope.ServiceProvider);
            var state = WorkflowState.Initial.WithInput("");

            await executor.ExecuteAsync(graph, state);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            await context.Response.WriteAsync($"event: error\ndata: {JsonSerializer.Serialize(new { message = ex.Message })}\n\n");
        }
    }

    private static IResult ExportWorkflow(string id, WorkflowStorage storage)
    {
        var workflow = storage.Get(id);
        if (workflow is null)
            return Results.NotFound(new { error = "Workflow not found" });

        var nodes = workflow.Nodes.Select(n => new NodeExportModel(n.Id, n.Type, JsonSerializer.Serialize(n.Config))).ToList();
        var edges = workflow.Edges.Select(e => new EdgeExportModel($"{e.SourceId}->{e.TargetId}", e.SourceId, e.TargetId, e.Type, null)).ToList();

        var export = new ExportModel(
            Id: workflow.Id,
            Name: workflow.Name,
            Description: workflow.Description,
            Nodes: nodes,
            Edges: edges,
            EntryNodeId: workflow.EntryNodeId,
            Version: "1.0"
        );

        return Results.Ok(export);
    }

    private static IResult ImportWorkflow([FromBody] ExportModel model, WorkflowStorage storage)
    {
        var nodes = model.Nodes.Select(n => new NodeModel(n.Id, n.Id, n.Type, JsonSerializer.Deserialize<Dictionary<string, object>>(n.Data) ?? new())).ToList();
        var edges = model.Edges.Select(e => new EdgeModel(e.Source, e.Target, e.Type)).ToList();

        var workflow = new WorkflowModel(
            Id: model.Id ?? Guid.NewGuid().ToString(),
            Name: model.Name,
            Description: model.Description,
            Nodes: nodes,
            Edges: edges,
            EntryNodeId: model.EntryNodeId
        );

        var stored = storage.Add(workflow);
        return Results.Created($"/workflows/{stored.Id}", new { id = stored.Id, name = stored.Name });
    }

    private static IGraph BuildGraph(StoredWorkflow workflow, IServiceProvider services)
    {
        var builder = new GraphBuilder();

        foreach (var node in workflow.Nodes)
        {
            var nodeInstance = CreateNode(node, services);
            builder.AddNode(node.Id, node.Name, nodeInstance);
        }

        foreach (var edge in workflow.Edges)
        {
            builder.AddEdge(new HardEdge(edge.SourceId, edge.TargetId));
        }

        if (!string.IsNullOrEmpty(workflow.EntryNodeId))
        {
            builder.SetEntry(workflow.EntryNodeId);
        }

        return builder.Build();
    }

    private static INode CreateNode(NodeModel model, IServiceProvider services)
    {
        return model.Type.ToLowerInvariant() switch
        {
            "llm" => new LlmNode(model.Id, model.Name, services.GetRequiredService<CodeAgentDemo.Providers.IChatProvider>(), new LlmNodeConfig()),
            "websearch" => new WebSearchNode(model.Id, model.Name, services.GetRequiredService<IWebSearchService>()),
            "ragsearch" => new RagSearchNode(model.Id, model.Name, services.GetRequiredService<IRagService>()),
            "skillmatch" => new SkillMatchNode(model.Id, model.Name, services.GetRequiredService<ISkillRegistry>()),
            "fallback" => new FallbackNode(model.Id, model.Name),
            _ => throw new InvalidOperationException($"Unknown node type: {model.Type}")
        };
    }
}

public record ExecuteRequest(string? Input);

public class SseEventStream : IEventStream
{
    private readonly HttpContext _context;

    public SseEventStream(HttpContext context)
    {
        _context = context;
    }

    public async Task EmitAsync(IWorkflowEvent? workflowEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflowEvent);
        var data = new
        {
            workflowEvent.EventType,
            workflowEvent.NodeId,
            workflowEvent.Timestamp,
            workflowEvent.Data
        };

        await _context.Response.WriteAsync($"event: {workflowEvent.EventType}\n", cancellationToken);
        await _context.Response.WriteAsync($"data: {JsonSerializer.Serialize(data)}\n\n", cancellationToken);
        await _context.Response.Body.FlushAsync(cancellationToken);
    }
}