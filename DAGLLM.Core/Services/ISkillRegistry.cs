namespace DAGLLM.Core.Services;

/// <summary>
/// Represents a skill match result from the registry.
/// </summary>
public sealed record SkillMatch(
    string SkillId,
    string SkillName,
    double Score,
    string? Description = null
);

/// <summary>
/// Interface for skill registry that matches queries to available skills.
/// </summary>
public interface ISkillRegistry
{
    /// <summary>
    /// Matches the given query against available skills.
    /// </summary>
    /// <param name="query">The query to match against skills.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of matched skills sorted by relevance score.</returns>
    Task<IReadOnlyList<SkillMatch>> MatchSkillsAsync(string query, CancellationToken cancellationToken = default);
}