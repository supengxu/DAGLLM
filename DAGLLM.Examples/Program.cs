using DAGLLM.Core;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Nodes;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;

namespace DAGLLM.Examples;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("=== DAGLLM Examples ===");
        Console.WriteLine();

        await SimpleWorkflowExample.Run();
        await ConditionalWorkflowExample.Run();
        await ErrorHandlingExample.Run();
    }
}

public class SimpleWorkflowExample
{
    public static async Task Run()
    {
        Console.WriteLine("--- Example 1: Simple Linear Workflow ---");
        Console.WriteLine();

        // Create a simple workflow: Start -> Process -> End
        var startNode = new SimpleNode("start", "Start", state =>
        {
            Console.WriteLine("[Start] Initializing workflow...");
            return new Dictionary<string, object?> { ["initialized"] = true };
        });

        var processNode = new SimpleNode("process", "Process", state =>
        {
            Console.WriteLine("[Process] Processing data...");
            var input = ((WorkflowState)state).Input ?? "default";
            return new Dictionary<string, object?> { ["processed"] = $"Result of: {input}" };
        });

        var endNode = new SimpleNode("end", "End", state =>
        {
            Console.WriteLine("[End] Finalizing workflow...");
            return new Dictionary<string, object?> { ["completed"] = true };
        });

        // Build the graph
        var graph = new GraphBuilder()
            .AddNode("start", "Start", startNode)
            .AddNode("process", "Process", processNode)
            .AddNode("end", "End", endNode)
            .AddEdge(new HardEdge("start", "process"))
            .AddEdge(new HardEdge("process", "end"))
            .SetEntry("start")
            .Build();

        // Execute the workflow
        var executor = new WorkflowExecutor();
        var initialState = WorkflowState.Initial.WithInput("Hello DAGLLM!");

        var result = await executor.ExecuteAsync(graph, initialState);

        Console.WriteLine($"Workflow status: {result.Status}");
        Console.WriteLine($"Final context: {string.Join(", ", result.Context.Select(kvp => $"{kvp.Key}={kvp.Value}"))}");
        Console.WriteLine();
    }
}

public class ConditionalWorkflowExample
{
    public static async Task Run()
    {
        Console.WriteLine("--- Example 2: Conditional Workflow ---");
        Console.WriteLine();

        // Create a workflow with conditional routing
        var entryNode = new SimpleNode("entry", "Entry", state =>
        {
            Console.WriteLine("[Entry] Checking input...");
            var input = ((WorkflowState)state).Input ?? "";
            var isValid = input.Contains("valid");
            return new Dictionary<string, object?> { ["isValid"] = isValid };
        });

        var successNode = new SimpleNode("success", "Success", state =>
        {
            Console.WriteLine("[Success] Input is valid!");
            return new Dictionary<string, object?> { ["result"] = "Validation passed" };
        });

        var failureNode = new SimpleNode("failure", "Failure", state =>
        {
            Console.WriteLine("[Failure] Input is invalid!");
            return new Dictionary<string, object?> { ["result"] = "Validation failed" };
        });

        // Build the graph with conditional edge
        var graph = new GraphBuilder()
            .AddNode("entry", "Entry", entryNode)
            .AddNode("success", "Success", successNode)
            .AddNode("failure", "Failure", failureNode)
            .AddEdge(new ConditionalEdge("entry", state =>
            {
                var ctx = ((WorkflowState)state).Context;
                return ctx.TryGetValue("isValid", out var v) && v is true ? "success" : "failure";
            }, new[] { "success", "failure" }))
            .SetEntry("entry")
            .Build();

        // Execute with valid input
        Console.WriteLine("Scenario 1: Valid input");
        var executor = new WorkflowExecutor();
        var result1 = await executor.ExecuteAsync(graph, WorkflowState.Initial.WithInput("valid data"));
        Console.WriteLine($"Result: {result1.Context["result"]}");
        Console.WriteLine();

        // Execute with invalid input
        Console.WriteLine("Scenario 2: Invalid input");
        var result2 = await executor.ExecuteAsync(graph, WorkflowState.Initial.WithInput("bad data"));
        Console.WriteLine($"Result: {result2.Context["result"]}");
        Console.WriteLine();
    }
}

public class ErrorHandlingExample
{
    public static async Task Run()
    {
        Console.WriteLine("--- Example 3: Error Handling ---");
        Console.WriteLine();

        // Create a workflow that might fail
        var riskyNode = new SimpleNode("risky", "Risky Operation", state =>
        {
            Console.WriteLine("[Risky] Attempting risky operation...");
            var input = ((WorkflowState)state).Input ?? "";
            if (input.Contains("fail"))
            {
                throw new InvalidOperationException("Simulated failure!");
            }
            return new Dictionary<string, object?> { ["risky_result"] = "Success" };
        });

        var fallbackNode = new FallbackNode("fallback", "Fallback", "Operation failed, using fallback response.");

        // Build graph - in real scenarios you'd use conditional logic to route to fallback
        var graph = new GraphBuilder()
            .AddNode("risky", "Risky Operation", riskyNode)
            .AddNode("fallback", "Fallback", fallbackNode)
            .AddEdge(new HardEdge("risky", "fallback"))
            .SetEntry("risky")
            .Build();

        // Execute with input that will fail
        Console.WriteLine("Scenario: Operation fails");
        var executor = new WorkflowExecutor();
        var result = await executor.ExecuteAsync(graph, WorkflowState.Initial.WithInput("this will fail"));

        Console.WriteLine($"Workflow status: {result.Status}");
        if (result.Error != null)
        {
            Console.WriteLine($"Error: {result.Error.Message}");
        }
        Console.WriteLine();
    }
}

public class SimpleNode : INode
{
    private readonly Func<IState, Dictionary<string, object?>> _action;

    public string Id { get; }
    public string Name { get; }

    public SimpleNode(string id, string name, Func<IState, Dictionary<string, object?>> action)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        _action = action ?? throw new ArgumentNullException(nameof(action));
    }

    public Task<INodeResult> ExecuteAsync(IState state, CancellationToken cancellationToken = default)
    {
        try
        {
            var output = _action(state);
            return Task.FromResult<INodeResult>(new SimpleNodeResult(output));
        }
        catch (Exception ex)
        {
            return Task.FromResult<INodeResult>(new SimpleNodeResult(null, false, ex.Message));
        }
    }
}

public class SimpleNodeResult : INodeResult
{
    public object? Output { get; }
    public bool IsSuccess { get; }
    public string? ErrorMessage { get; }

    public SimpleNodeResult(object? output, bool isSuccess = true, string? errorMessage = null)
    {
        Output = output;
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }
}
