using Microsoft.Extensions.DependencyInjection;
using Shared.Cqrs.Abstractions;

namespace RealEstate.Application.Common.Background
{
    public sealed class BackgroundCommandTask<TCommand>(Func<IDispatcher, CancellationToken, Task> execute)
        : IBackgroundTask
        where TCommand : ICommand
    {
        public async Task ExecuteAsync(IServiceProvider serviceProvider, CancellationToken ct)
        {
            var dispatcher = serviceProvider.GetRequiredService<IDispatcher>();
            await execute(dispatcher, ct);
        }
    }
}
