namespace RealEstate.API.Common.HttpFormatter
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public T? Data { get; set; }
        public List<ApiError>? Errors { get; set; }
        public string TraceId { get; set; } = string.Empty;

        public static ApiResponse<T> SuccessResponse(
            T data,
            HttpContext context,
            int statusCode = StatusCodes.Status200OK)
            => new()
            {
                Success = true,
                StatusCode = statusCode,
                Data = data,
                TraceId = context.TraceIdentifier
            };

        public static ApiResponse<T> FailureResponse(
            HttpContext context,
            int statusCode,
            params ApiError[] errors)
            => new()
            {
                Success = false,
                StatusCode = statusCode,
                Errors = errors.ToList(),
                TraceId = context.TraceIdentifier
            };

        public static ApiResponse<T> ValidationFailure(
            HttpContext context,
            IEnumerable<ApiError> errors)
            => new()
            {
                Success = false,
                StatusCode = StatusCodes.Status400BadRequest,
                Errors = errors.ToList(),
                TraceId = context.TraceIdentifier
            };
    }

    public class ApiError
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Field { get; set; }
    }
}
