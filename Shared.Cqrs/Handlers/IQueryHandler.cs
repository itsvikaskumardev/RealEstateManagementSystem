using Shared.Cqrs.Abstractions;

namespace Shared.Cqrs.Handlers
{
    public interface IQueryHandler<TQuery, TResult>
        where TQuery : IQuery<TResult>
    {
        Task<TResult> HandleAsync(TQuery query, CancellationToken ct = default);
    }
}
