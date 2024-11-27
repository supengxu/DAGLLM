namespace DAGLLM.Core.State;

public sealed class AppendReducer<T> : IStateReducer<IReadOnlyList<T>>
{
    public IReadOnlyList<T> Reduce(IReadOnlyList<T>? existingValue, object? newValue)
    {
        var list = existingValue?.ToList() ?? new List<T>();

        if (newValue is IEnumerable<T> enumerable)
        {
            list.AddRange(enumerable);
        }
        else if (newValue is T item)
        {
            list.Add(item);
        }

        return list;
    }
}