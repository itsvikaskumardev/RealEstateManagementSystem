namespace Shared.Cqrs.Abstractions
{
    public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

    public interface IPipelineBehavior<in TRequest, TResponse>
        where TRequest : notnull
    {
        Task<TResponse> HandleAsync(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken = default);
    }

    public readonly record struct CqrsUnit
    {
        public static readonly CqrsUnit Value = new();
    }
}
