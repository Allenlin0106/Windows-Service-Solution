namespace RemoteControl.Common
{
    public enum ErrorCode
    {
        None = 0,
        ValidationFailed = 1001,
        Unauthorized = 1002,
        Forbidden = 1003,
        NotFound = 1004,
        RateLimited = 1005,
        RequestTooLarge = 1006,
        Timeout = 1007,
        BusinessError = 2000,
        InternalError = 5000
    }

    public class ApiResponse
    {
        public bool Success { get; set; }
        public ErrorCode ErrorCode { get; set; }
        public string Message { get; set; }
        public string CorrelationId { get; set; }

        public static ApiResponse Ok()
        {
            return new ApiResponse { Success = true };
        }

        public static ApiResponse Fail(ErrorCode code, string message)
        {
            return new ApiResponse { Success = false, ErrorCode = code, Message = message };
        }
    }

    public class ApiResponse<T> : ApiResponse
    {
        public T Data { get; set; }

        public static ApiResponse<T> Ok(T data)
        {
            return new ApiResponse<T> { Success = true, Data = data };
        }

        public static new ApiResponse<T> Fail(ErrorCode code, string message)
        {
            return new ApiResponse<T> { Success = false, ErrorCode = code, Message = message };
        }
    }
}
