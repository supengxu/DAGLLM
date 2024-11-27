namespace DAGLLM.Core.State;

public sealed class MergeDictionaryReducer : IStateReducer<Dictionary<string, object>>
{
    public Dictionary<string, object> Reduce(Dictionary<string, object>? existingValue, object? newValue)
    {
        var result = existingValue is null 
            ? new Dictionary<string, object>() 
            : new Dictionary<string, object>(existingValue);

        if (newValue is IDictionary<string, object> dict)
        {
            foreach (var kvp in dict)
            {
                result[kvp.Key] = kvp.Value;
            }
        }

        return result;
    }
}