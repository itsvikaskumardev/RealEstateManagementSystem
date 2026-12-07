using Microsoft.Extensions.Logging;
using Shared.Cqrs.Abstractions;

namespace RealEstate.Application.Common.Behaviors
{
    public class LoggingBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(
            ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> HandleAsync(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Handling {RequestName}",
                typeof(TRequest).Name);

            var response = await next();

            _logger.LogInformation(
                "Handled {RequestName}",
                typeof(TRequest).Name);

            return response;
        }
    }
}
