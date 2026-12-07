using System.Diagnostics;
using System.Security.Claims;

namespace RealEstate.API.Middleware
{
    public class RequestLoggingMiddleware
    {
        private const string RequestIdHeader = "X-Request-ID";
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.StartsWithSegments("/health"))
            {
                await _next(context);
                return;
            }

            var incomingId = context.Request.Headers[RequestIdHeader].FirstOrDefault();
            var requestId = !string.IsNullOrWhiteSpace(incomingId)
                            && incomingId.Length <= 64
                            && !incomingId.Any(char.IsControl)
                ? incomingId
                : Guid.NewGuid().ToString("N");

            context.TraceIdentifier = requestId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[RequestIdHeader] = requestId;
                return Task.CompletedTask;
            });

            var startTime = Stopwatch.GetTimestamp();
            var method = context.Request.Method;
            var path = context.Request.Path;
            var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["RequestId"] = requestId
            }))
            {
                _logger.LogInformation(
                    "HTTP {Method} {Path} started from {ClientIp}",
                    method, path, clientIp);

                try
                {
                    await _next(context);
                }
                catch (Exception ex)
                {
                    var elapsedMs = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
                    _logger.LogError(
                        ex,
                        "HTTP {Method} {Path} threw an unhandled exception after {ElapsedMs:0.0} ms",
                        method, path, elapsedMs);
                    throw;
                }

                var durationMs = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
                var statusCode = context.Response.StatusCode;
                var userId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

                var logLevel = statusCode >= 500
                    ? LogLevel.Error
                    : statusCode >= 400
                        ? LogLevel.Warning
                        : LogLevel.Information;

                _logger.Log(
                    logLevel,
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs:0.0} ms (User: {UserId})",
                    method, path, statusCode, durationMs, userId);
            }
        }
    }
}
