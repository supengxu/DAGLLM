using CodeAgentDemo.Models;

namespace DAGLLM.Core.Nodes;

/// <summary>
/// Configuration for the LLM node.
/// </summary>
public sealed record LlmNodeConfig
{
    /// <summary>
    /// Gets or sets the system prompt to set the assistant's behavior.
    /// </summary>
    public string? SystemPrompt { get; init; }

    /// <summary>
    /// Gets or sets the model identifier to use.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>
    /// Gets or sets the temperature for response generation.
    /// </summary>
    public double Temperature { get; init; } = 0.7;

    /// <summary>
    /// Gets or sets the maximum tokens for the response.
    /// </summary>
    public int MaxTokens { get; init; } = 4096;
}