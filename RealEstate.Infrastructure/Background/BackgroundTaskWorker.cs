using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RealEstate.Application.Common.Background;

namespace RealEstate.Infrastructure.Background
{
    internal sealed class BackgroundTaskWorker(
        IServiceScopeFactory scopeFactory,
        IBackgroundTaskQueue queue,
        ILogger<BackgroundTaskWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                IBackgroundTask task;
                try
                {
                    task = await queue.DequeueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                using var scope = scopeFactory.CreateScope();

                try
                {
                    await task.ExecuteAsync(scope.ServiceProvider, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Background task {TaskType} execution failed.", task.GetType().Name);
                }
            }
        }
    }
}
