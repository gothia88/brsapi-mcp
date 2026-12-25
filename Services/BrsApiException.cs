namespace BrsApiMcp.Services;

public sealed class BrsApiException(int statusCode, string body)
    : Exception($"BrsApi request failed with HTTP {statusCode}: {Truncate(body, 600)}")
{
    public int StatusCode { get; } = statusCode;

    public string Body { get; } = body;

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength] + "...";
}
