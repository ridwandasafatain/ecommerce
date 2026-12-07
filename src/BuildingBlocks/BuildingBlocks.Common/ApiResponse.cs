namespace BuildingBlocks.Common
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T Data { get; set; }
        public string? ErrorMessage { get; set; }
        public string? CorrelationId { get; set; }

        public static ApiResponse<T> SuccessResult(T data, string? correlationId = null)
        {
            return new ApiResponse<T>
            {
                Success = true,
                Data = data,
                CorrelationId = correlationId
            };
        }

        public static ApiResponse<T> FailureResult(string errorMessage, string? correlationId = null)
        {
            return new ApiResponse<T>
            {
                Success = false,
                ErrorMessage = errorMessage,
                CorrelationId = correlationId
            };
        }
    }
}
