using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using DAGLLM.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace DAGLLM.Core.Events;

public sealed class ServerSentEventStream : IEventStream
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, SubscriberContext>> _subscribers = new();

    public async Task EmitAsync(IWorkflowEvent workflowEvent, CancellationToken cancellationToken = default)
    {
        var tasks = _subscribers.Values
            .SelectMany(subscribers => subscribers.Values)
            .Select(async sub =>
            {
                await sub.Channel.Writer.WriteAsync(workflowEvent, cancellationToken);
            });
        await Task.WhenAll(tasks);
    }

    public Guid AddSubscriber(string executionId, HttpResponse response)
    {
        var channel = Channel.CreateUnbounded<IWorkflowEvent>();

        var subscriberId = Guid.NewGuid();
        var subscribers = _subscribers.GetOrAdd(executionId, _ => new ConcurrentDictionary<Guid, SubscriberContext>());

        var context = new SubscriberContext(response, channel);
        subscribers.TryAdd(subscriberId, context);

        _ = Task.Run(async () => await StreamEventsAsync(subscriberId, executionId, cancellationToken: default), cancellationToken: default);

        return subscriberId;
    }

    public async Task EmitAsync(string executionId, IWorkflowEvent workflowEvent, CancellationToken cancellationToken = default)
    {
        if (_subscribers.TryGetValue(executionId, out var subscribers))
        {
            var tasks = subscribers.Values.Select(async sub =>
            {
                await sub.Channel.Writer.WriteAsync(workflowEvent, cancellationToken);
            });
            await Task.WhenAll(tasks);
        }
    }

    private async Task StreamEventsAsync(Guid subscriberId, string executionId, CancellationToken cancellationToken)
    {
        if (!_subscribers.TryGetValue(executionId, out var subscribers))
            return;

        if (!subscribers.TryGetValue(subscriberId, out var context))
            return;

        try
        {
            await foreach (var workflowEvent in context.Channel.Reader.ReadAllAsync(cancellationToken))
            {
                var json = JsonSerializer.Serialize(new
                {
                    type = workflowEvent.EventType,
                    nodeId = workflowEvent.NodeId,
                    timestamp = workflowEvent.Timestamp,
                    data = workflowEvent.Data
                });

                await context.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                await context.Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            RemoveSubscriber(executionId, subscriberId);
        }
    }

    public void RemoveSubscriber(string executionId, Guid subscriberId)
    {
        if (_subscribers.TryGetValue(executionId, out var subscribers))
        {
            subscribers.TryRemove(subscriberId, out var context);
            context?.Channel.Writer.Complete();

            if (subscribers.IsEmpty)
            {
                _subscribers.TryRemove(executionId, out _);
            }
        }
    }

    private sealed class SubscriberContext
    {
        public HttpResponse Response { get; }
        public Channel<IWorkflowEvent> Channel { get; }

        public SubscriberContext(HttpResponse response, Channel<IWorkflowEvent> channel)
        {
            Response = response;
            Channel = channel;
        }
    }
}