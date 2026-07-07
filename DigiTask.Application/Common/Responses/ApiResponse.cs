namespace DigiTask.Application.Common.Responses
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Status { get; set; }
        public T? Data { get; set; }

        public static ApiResponse<T> SuccessResponse(T data, string message = "Request successful", int status = 200) =>
            new()
            {
                Success = true,
                Message = message,
                Status = status,
                Data = data
            };

        public static ApiResponse<T> FailureResponse(string message, int status = 400) =>
            new()
            {
                Success = false,
                Message = message,
                Status = status,
                Data = default
            };
    }
}
