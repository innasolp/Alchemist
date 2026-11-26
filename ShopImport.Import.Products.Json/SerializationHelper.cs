using System.Text.Json;

namespace ShopImport.Catalog.Products;

internal static class SerializationHelper
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool TryDeserialize<T>(this string json, out T? result)
    {
        try
        {
            result = JsonSerializer.Deserialize<T>(json, _options);
            return result != null;
        }
        catch (JsonException)
        {
            result = default;
            return false;
        } 
    }
}