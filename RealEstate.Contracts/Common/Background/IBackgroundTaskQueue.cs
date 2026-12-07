namespace RealEstate.Application.Common.Background
{
    public interface IBackgroundTaskQueue
    {
        ValueTask QueueAsync(IBackgroundTask task, CancellationToken ct = default);

        ValueTask<IBackgroundTask> DequeueAsync(CancellationToken ct);
    }
}
