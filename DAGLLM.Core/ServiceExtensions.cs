using System.IO;
using Microsoft.Extensions.DependencyInjection;
using DAGLLM.Core.Checkpoint;
using DAGLLM.Core.Events;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;

namespace DAGLLM.Core;

public static class ServiceExtensions
{
    public static IServiceCollection AddCoreServices(this IServiceCollection services, string? checkpointsDirectory = null)
    {
        services.AddSingleton<StateReducerRegistry>();

        services.AddSingleton<GraphBuilder>();
        services.AddSingleton<GraphValidator>();
        
        var checkpointerDir = checkpointsDirectory ?? Path.Combine(Path.GetTempPath(), "dagllm-checkpoints");
        services.AddSingleton<ICheckpointer>(new JsonCheckpointer(checkpointerDir));

        services.AddSingleton<IExecutor, WorkflowExecutor>();

        services.AddSingleton<IEventStream, ServerSentEventStream>();

        return services;
    }

    /// <summary>
    /// Registers domain services like skill registry, web search, and RAG.
    /// </summary>
    public static IServiceCollection AddProviders(this IServiceCollection services)
    {
        services.AddSingleton<ISkillRegistry, SkillRegistry>();
        services.AddSingleton<IWebSearchService, WebSearchServiceImpl>();
        services.AddSingleton<IRagService, RagServiceImpl>();

        return services;
    }
}

public class SkillRegistry : ISkillRegistry
{
    private readonly Dictionary<string, (Type Type, string Name, string Description)> _skills = new();
    
    public void RegisterSkill(string name, Type skillType, string? description = null)
    {
        _skills[name] = (skillType, name, description ?? string.Empty);
    }
    
    public Type? GetSkill(string name)
    {
        var entry = _skills.GetValueOrDefault(name);
        return entry.Type;
    }
    
    public Task<IReadOnlyList<SkillMatch>> MatchSkillsAsync(string query, CancellationToken cancellationToken = default)
    {
        var matches = _skills.Values
            .Select(s => new SkillMatch(s.Name, s.Name, 0.5, s.Description))
            .ToList();
        return Task.FromResult<IReadOnlyList<SkillMatch>>(matches);
    }
}

public class WebSearchServiceImpl : IWebSearchService
{
    public Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int maxResults = 10, CancellationToken cancellationToken = default)
    {
        var results = new List<WebSearchResult>
        {
            new("Search Result", "https://example.com", $"Result for: {query}")
        };
        return Task.FromResult<IReadOnlyList<WebSearchResult>>(results);
    }
}

public class RagServiceImpl : IRagService
{
    public Task<IReadOnlyList<RagResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default)
    {
        var results = new List<RagResult>
        {
            new("Content", "source", 0.5, 0)
        };
        return Task.FromResult<IReadOnlyList<RagResult>>(results);
    }
}