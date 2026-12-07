using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using RealEstate.API.Common.HttpFormatter;
using RealEstate.Application.Common.Exceptions;
using RealEstate.Domain.Exceptions;

namespace RealEstate.API.Middleware
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger,
            IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken ct)
        {
            if (exception is ValidationException validationException)
            {
                _logger.LogWarning("Validation failed for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

                var errors = validationException.Errors
                    .Select(e => new ApiError
                    {
                        Code = "VALIDATION_ERROR",
                        Message = e.ErrorMessage,
                        Field = e.PropertyName
                    });

                var validationResponse = ApiResponse<object?>.ValidationFailure(httpContext, errors);

                httpContext.Response.StatusCode = validationResponse.StatusCode;
                await httpContext.Response.WriteAsJsonAsync(validationResponse, ct);
                return true;
            }

            var (statusCode, code, message) = exception switch
            {
                BadRequestException => (StatusCodes.Status400BadRequest, "BAD_REQUEST", exception.Message),
                UnauthorizedException => (StatusCodes.Status401Unauthorized, "UNAUTHORIZED", exception.Message),
                ForbiddenAccessException => (StatusCodes.Status403Forbidden, "FORBIDDEN", exception.Message),
                NotFoundException or PropertyNotFoundException => (StatusCodes.Status404NotFound, "NOT_FOUND", exception.Message),
                ConflictException => (StatusCodes.Status409Conflict, "CONFLICT", exception.Message),
                InternalServerException => (StatusCodes.Status500InternalServerError, "INTERNAL_SERVER_ERROR",
                    _environment.IsDevelopment() ? exception.Message : "An unexpected error occurred."),
                _ => (StatusCodes.Status500InternalServerError, "INTERNAL_SERVER_ERROR",
                    _environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.")
            };

            if (statusCode >= StatusCodes.Status500InternalServerError)
                _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
            else
                _logger.LogWarning("Request failed with {StatusCode}: {Message}", statusCode, exception.Message);

            var response = ApiResponse<object?>.FailureResponse(
                httpContext,
                statusCode,
                new ApiError { Code = code, Message = message });

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(response, ct);

            return true;
        }
    }
}
