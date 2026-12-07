namespace RealEstate.Application.Common.Background
{
    public interface IBackgroundTask
    {
        Task ExecuteAsync(IServiceProvider serviceProvider, CancellationToken ct);
    }
}
