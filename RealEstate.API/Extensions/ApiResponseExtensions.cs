using RealEstate.API.Common.HttpFormatter;

namespace RealEstate.API.Extensions
{
    public static class ApiResponseExtensions
    {
        public static IResult ToResult<T>(this ApiResponse<T> response)
        {
            return Results.Json(response, statusCode: response.StatusCode);
        }

        public static IResult OkResponse<T>(this HttpContext context, T data)
            => ApiResponse<T>.SuccessResponse(data, context, StatusCodes.Status200OK).ToResult();

        public static IResult CreatedResponse<T>(this HttpContext context, T data)
            => ApiResponse<T>.SuccessResponse(data, context, StatusCodes.Status201Created).ToResult();

        public static IResult FailResponse(
            this HttpContext context,
            int statusCode,
            string code,
            string message,
            string? field = null)
            => ApiResponse<object?>.FailureResponse(
                context,
                statusCode,
                new ApiError { Code = code, Message = message, Field = field }).ToResult();
    }
}
