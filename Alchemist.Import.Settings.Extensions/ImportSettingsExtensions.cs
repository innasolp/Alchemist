using System.Text.Json;
using System.Text.Json.Serialization;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.Extensions;

public static class ImportSettingsExtensions
{
    public static T? ToImportSettings<T>(this IShopSettings shopSettings, params JsonConverter[] jsonConverters)
    where T : IImportSettings
    {
        var option = JsonSerializerOptionsFactory.GetDefaultImportSettingsSerializationOptions<T>();
        jsonConverters.ToList().ForEach(option.Converters.Add);

        var model = shopSettings.JsonValue != null
            ? JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString(), option)
            : default;
        return model;
    }

    public static T ToShopImportSettings<T>(this IShopSettings shopSettings, params JsonConverter[] jsonConverters)
        where T : IShopImportSettings
    {
        var options = JsonSerializerOptionsFactory.GetDefaultShopImportSettingsSerializationOptions<T>();
        jsonConverters.ToList().ForEach(options.Converters.Add);

        var model = JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString(), options);

        return model;
    }

    public static T? ToImportServiceSettings<T>(this IShopSettings shopSettings,
    params JsonConverter[] jsonConverters)
        where T : IServiceSettings
    {
        var option = JsonSerializerOptionsFactory.GetDefaultServiceSerializationOptions<T>();
        jsonConverters.ToList().ForEach(option.Converters.Add);

        var model = shopSettings.JsonValue != null
            ? JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString(), option)
            : default;
        return model;
    }
}