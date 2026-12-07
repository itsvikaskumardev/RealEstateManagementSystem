using System.Threading.Channels;
using RealEstate.Application.Common.Background;

namespace RealEstate.Infrastructure.Background
{
    internal sealed class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly Channel<IBackgroundTask> _channel = Channel.CreateUnbounded<IBackgroundTask>();

        public ValueTask QueueAsync(IBackgroundTask task, CancellationToken ct = default)
        {
            return _channel.Writer.WriteAsync(task, ct);
        }

        public ValueTask<IBackgroundTask> DequeueAsync(CancellationToken ct)
        {
            return _channel.Reader.ReadAsync(ct);
        }
    }
}
