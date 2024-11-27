using DAGLLM.Core.Interfaces;

namespace DAGLLM.Core.State;

public sealed class StateReducerRegistry
{
    private readonly Dictionary<string, IStateReducer<object>> _reducers = new();
    private readonly Dictionary<Type, IStateReducer<object>> _typeReducers = new();

    public StateReducerRegistry()
    {
        RegisterDefaultReducers();
    }

    private void RegisterDefaultReducers()
    {
        Register<string>("Input", new ReplaceReducer<string>());
        Register<string?>("Error", new ReplaceReducer<string?>());
        Register<WorkflowStatus>("Status", new ReplaceReducer<WorkflowStatus>());
    }

    public void Register<T>(string fieldName, IStateReducer<T> reducer)
    {
        _reducers[fieldName] = new TypedReducerAdapter<T>(reducer);
    }

    public void RegisterForType<T>(IStateReducer<T> reducer)
    {
        _typeReducers[typeof(T)] = new TypedReducerAdapter<T>(reducer);
    }

    public object? Reduce<T>(string fieldName, T? existingValue, object? newValue)
    {
        if (_reducers.TryGetValue(fieldName, out var reducer))
        {
            return reducer.Reduce(existingValue, newValue);
        }

        if (newValue is T typed)
            return typed;

        if (newValue is null)
            return existingValue;

        return newValue;
    }

    public object? Reduce(string fieldName, object? existingValue, object? newValue)
    {
        if (_reducers.TryGetValue(fieldName, out var reducer))
        {
            return reducer.Reduce(existingValue, newValue);
        }

        return newValue ?? existingValue;
    }

    private sealed class TypedReducerAdapter<T> : IStateReducer<object>
    {
        private readonly IStateReducer<T> _inner;

        public TypedReducerAdapter(IStateReducer<T> inner)
        {
            _inner = inner;
        }

        public object? Reduce(object? existingValue, object? newValue)
        {
            return _inner.Reduce(
                existingValue is T t ? t : default,
                newValue
            );
        }
    }
}