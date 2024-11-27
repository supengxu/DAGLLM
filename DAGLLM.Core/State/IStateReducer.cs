namespace DAGLLM.Core.State;

public interface IStateReducer<T>
{
    T? Reduce(T? existingValue, object? newValue);
}