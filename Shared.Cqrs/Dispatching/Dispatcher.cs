using Microsoft.Extensions.DependencyInjection;
using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Handlers;

namespace Shared.Cqrs.Dispatching
{
    public sealed class Dispatcher : IDispatcher
    {
        private readonly IServiceProvider _provider;

        public Dispatcher(IServiceProvider provider)
        {
            _provider = provider;
        }

        public Task SendAsync<TCommand>(
            TCommand command,
            CancellationToken ct = default)
            where TCommand : ICommand
        {
            var handler = _provider.GetRequiredService<ICommandHandler<TCommand>>();
            return ExecutePipeline<TCommand, CqrsUnit>(
                command,
                async () =>
                {
                    await handler.HandleAsync(command, ct);
                    return CqrsUnit.Value;
                },
                ct);
        }

        public Task<TResult> SendAsync<TCommand, TResult>(
            TCommand command,
            CancellationToken ct = default)
            where TCommand : ICommand<TResult>
        {
            var handler = _provider.GetRequiredService<ICommandHandler<TCommand, TResult>>();
            return ExecutePipeline(
                command,
                () => handler.HandleAsync(command, ct),
                ct);
        }

        public Task<TResult> QueryAsync<TQuery, TResult>(
            TQuery query,
            CancellationToken ct = default)
            where TQuery : IQuery<TResult>
        {
            var handler = _provider.GetRequiredService<IQueryHandler<TQuery, TResult>>();
            return ExecutePipeline(
                query,
                () => handler.HandleAsync(query, ct),
                ct);
        }

        private Task<TResponse> ExecutePipeline<TRequest, TResponse>(
            TRequest request,
            RequestHandlerDelegate<TResponse> handlerDelegate,
            CancellationToken ct)
            where TRequest : notnull
        {
            var behaviors = _provider.GetServices<IPipelineBehavior<TRequest, TResponse>>();
            var pipeline = handlerDelegate;

            foreach (var behavior in behaviors.Reverse())
            {
                var next = pipeline;
                pipeline = () => behavior.HandleAsync(request, next, ct);
            }

            return pipeline();
        }
    }
}
