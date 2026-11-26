using System.Text.Json.Serialization;

namespace ShopImport.RequestOptions;

public enum LoadingType
{
    Simple,
    Route,
    RequestFinished,
    Response,
    Api,
    WaitForUrl
}

public class RequestOptions
{
    public string? RouteUrlFormat { get; set; } = null;

    public int? RequestTimeoutMilliseconds { get; set; } = null;

    public Dictionary<string, object>? Parameters { get; set; } = null;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LoadingType? LoadingType { get; set; } = null;

    public string? HttpMethod { get; set; } = null;

    public object? Data { get; set; } = null;

    public int PauseTimeoutMilliseconds {get;set;} = 30000;
}