namespace DAGLLM.Core.State;

public sealed class ReplaceReducer<T> : IStateReducer<T>
{
    public T Reduce(T? existingValue, object? newValue)
    {
        if (newValue is T typed)
            return typed;
        
        if (newValue is null)
            return existingValue!;
        
        throw new InvalidOperationException($"Cannot replace {typeof(T).Name} with {newValue.GetType().Name}");
    }
}