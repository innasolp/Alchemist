using System.Text.Json.Nodes;
using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ShopImport.Import.Settings.JsonAdapter;

public static class ShopSettingsJsonAdapterDependencyInjection
{
    public static IServiceCollection AddSettingsJsonAdapter
        (this IServiceCollection services, string jsonFilePath)
    {
        return services.AddSingleton<ISettingsAdapter>(sd =>
        {
            var settingsLoader = sd.GetRequiredService<ISettingsLoader<JsonObject>>();
            return new ShopSettingsJsonAdapter(jsonFilePath, settingsLoader);
        });
    }

    public static IServiceCollection AddKeyedSettingsJsonAdapter
        (this IServiceCollection services, string jsonFilePath, object key)
    {
        return services.AddKeyedSingleton<ISettingsAdapter>(key, (sd, serviceKey) =>
        {
            var settingsLoader = sd.GetRequiredKeyedService<ISettingsLoader<JsonObject>>(serviceKey);
            return new ShopSettingsJsonAdapter(jsonFilePath, settingsLoader);
        });
    }
}