using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;

namespace OntologyPlayground.Application.Tests.Fakes;

internal sealed class RecordingEventFeed : ISessionEventFeed
{
    private readonly List<PipelineEvent> _events = [];

    public IReadOnlyList<PipelineEvent> Events => _events;

    public PipelineEvent Publish(SessionId sessionId, PipelineEvent pipelineEvent)
    {
        var published = pipelineEvent with { Sequence = _events.Count + 1 };
        _events.Add(published);
        return published;
    }

    public async IAsyncEnumerable<PipelineEvent> SubscribeAsync(SessionId sessionId, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var pipelineEvent in _events)
        {
            yield return pipelineEvent;
        }

        await Task.CompletedTask;
    }

    public void Remove(SessionId sessionId) => _events.Clear();
}
