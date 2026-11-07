using Alchemist.Import.Settings.Extensions;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Alchemist.Import.Settings.DataAdapter;

public static class EntityExtensions
{
    public static T? ToImportServiceSettings<T>(this IShopSettings shopSettings,
    IJsonSerializerOptionsFactory jsonSerializerOptionsFactory,
    params JsonConverter[] jsonConverters)
        where T : IServiceSettings
    {
        var option = jsonSerializerOptionsFactory.GetDefaultServiceSerializationOptions<T>();
        jsonConverters.ToList().ForEach(option.Converters.Add);

        var model = shopSettings.JsonValue != null
            ? JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString(), option)
            : default;
        return model;
    }

    internal static IShopSettings ToShopSettings<T>(this T shopSettings,
    IJsonSerializerOptionsFactory jsonSerializerOptionsFactory,
    JsonSerializerOptions? options = null)
        where T : class, IShopSettings, new()
    {
        options ??= jsonSerializerOptionsFactory.GetDefaultShopSettingsServiceSerializationOptions<T>();

        var json = JsonSerializer.Serialize(shopSettings, options);

        return new T
        {
            Id = shopSettings.Id,
            JsonValue = json,
            ShopId = shopSettings.ShopId,
            Type = shopSettings.Type,
            Name = shopSettings.Name,
            ParentSettingsId = shopSettings.ParentSettingsId
        };
    }

    public static T ToImportSettings<T>(this IShopSettings shopSettings,
    IJsonSerializerOptionsFactory jsonSerializerOptionsFactory,
    params JsonConverter[] jsonConverters)
        where T : IImportSettings
    {
        var options = jsonSerializerOptionsFactory.GetDefaultImportSettingsSerializationOptions<T>();
        jsonConverters.ToList().ForEach(options.Converters.Add);

        var model = JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString(), options);

        return model;
    }
}
