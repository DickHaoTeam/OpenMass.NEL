namespace Mass.Common.Models;

public class ApiResponse : ApiResponseBase<ApiResponse>
{
    public static ApiResponse Create()
        => new();

    public static ApiResponse<T> Create<T>()
        => new();
}

public class ApiResponse<T> : ApiResponseBase<ApiResponse<T>>
{
    public T? Data { get; set; }

    public ApiResponse<T> SetData(T data)
    {
        Data = data;
        return this;
    }
}
