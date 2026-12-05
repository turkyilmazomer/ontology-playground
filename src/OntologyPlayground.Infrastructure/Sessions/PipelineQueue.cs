using System.Threading.Channels;
using Microsoft.Extensions.Options;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;

namespace OntologyPlayground.Infrastructure.Sessions;

/// <summary>A bounded in-process queue of pipeline runs.</summary>
internal sealed class PipelineQueue(IOptions<SessionStorageOptions> options) : IPipelineScheduler
{
    private readonly Channel<SessionId> _channel = Channel.CreateBounded<SessionId>(
        new BoundedChannelOptions(options.Value.PipelineQueueCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });

    public ChannelReader<SessionId> Reader => _channel.Reader;

    public bool TrySchedule(SessionId sessionId) => _channel.Writer.TryWrite(sessionId);
}
