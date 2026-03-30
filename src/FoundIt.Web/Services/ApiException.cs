namespace FoundIt.Web.Services;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public string? Detail { get; }

    public ApiException(int statusCode, string title, string? detail = null)
        : base(detail ?? title)
    {
        StatusCode = statusCode;
        Detail = detail;
    }
}
