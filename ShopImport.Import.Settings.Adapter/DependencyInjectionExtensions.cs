using System.Text.Json.Nodes;
using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ShopSettings.Interfaces;

using SettingsDataAdapterFactory = System.Collections.Generic.IDictionary<ShopSettings.Interfaces.ShopSettingType,
    System.Func<ShopSettings.Interfaces.ShopSettingType,
        ShopSettings.Interfaces.IShopSettingsDataService,
        Import.Settings.Interfaces.ISettingsLoader<System.Text.Json.Nodes.JsonObject>,
        ShopImport.Import.Settings.DataAdapter.ISettingsDataAdapter>>;

using SettingsDataAdapterFactoryImpl = System.Collections.Generic.Dictionary<ShopSettings.Interfaces.ShopSettingType,
    System.Func<ShopSettings.Interfaces.ShopSettingType,
        ShopSettings.Interfaces.IShopSettingsDataService,
        Import.Settings.Interfaces.ISettingsLoader<System.Text.Json.Nodes.JsonObject>,
        ShopImport.Import.Settings.DataAdapter.ISettingsDataAdapter>>;

namespace ShopImport.Import.Settings.DataAdapter;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddSettingsDataAdapter
        (this IServiceCollection services, ShopSettingType shopSettingType)
    {
        return services.AddSingleton<ISettingsAdapter, SettingsDataAdapter>(
            serviceProvider =>
        {
            var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
            var settingsLoader = serviceProvider.GetRequiredService<ISettingsLoader<JsonObject>>();
            return new SettingsDataAdapter(dataService, settingsLoader, shopSettingType);
        });
    }

    public static IServiceCollection AddKeyedSettingsDataAdapter
        (this IServiceCollection services, ShopSettingType shopSettingType, object key)
    {
        return services.AddKeyedSingleton<ISettingsAdapter, SettingsDataAdapter>(
            key,
            (serviceProvider, key) =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var settingsLoader = serviceProvider.GetRequiredService<ISettingsLoader<JsonObject>>();
                return new SettingsDataAdapter(dataService, settingsLoader, shopSettingType);
            });
    }

    public static IServiceCollection AddTypedSettingsDataAdapter
        (this IServiceCollection services, ShopSettingType shopSettingType)
    {
        return services.AddSingleton<ISettingsDataAdapter, SettingsDataAdapter>(
            serviceProvider =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var settingsLoader = serviceProvider.GetRequiredService<ISettingsLoader<JsonObject>>();
                return new SettingsDataAdapter(dataService, settingsLoader, shopSettingType);
            });
    }

    public static IServiceCollection AddKeyedTypedSettingsDataAdapter
        (this IServiceCollection services, ShopSettingType shopSettingType, object key)
    {
        return services.AddKeyedSingleton<ISettingsDataAdapter, SettingsDataAdapter>(
            key,
            (serviceProvider, key) =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var settingsLoader = serviceProvider.GetKeyedService<ISettingsLoader<JsonObject>>(key)
                    ?? serviceProvider.GetRequiredService<ISettingsLoader<JsonObject>>();
                return new SettingsDataAdapter(dataService, settingsLoader, shopSettingType);
            });
    }

    public static IServiceCollection AddSettingsDataAdapterToCollection(this IServiceCollection services,
        ShopSettingType shopSettingType, object key)
    {
        var factoryDictionaryDescriptor = services.FirstOrDefault(sd => sd.IsKeyedService && sd.ServiceKey == key
            && sd.ServiceType == typeof(SettingsDataAdapterFactory));
        var factories = factoryDictionaryDescriptor?.KeyedImplementationInstance as SettingsDataAdapterFactory
            ?? new SettingsDataAdapterFactoryImpl();
        if (factoryDictionaryDescriptor == null)
            services.AddKeyedSingleton<SettingsDataAdapterFactory>(key, factories);

        factories.Add(shopSettingType, (shopSettingType, settingsDataService, settingsLoader) =>
                        new SettingsDataAdapter(settingsDataService, settingsLoader, shopSettingType));

        var adapterDictionaryDescriptor = services.FirstOrDefault(sd => sd.IsKeyedService && sd.ServiceKey == key
            && sd.ServiceType == typeof(IDictionary<ShopSettingType, ISettingsDataAdapter>));
        if (adapterDictionaryDescriptor == null)
            services.AddKeyedSingleton<IDictionary<ShopSettingType, ISettingsDataAdapter>>(key, (serviceProvider, key) =>
            {
                var settingsDataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var settingsLoader = serviceProvider.GetKeyedService<ISettingsLoader<JsonObject>>(key)
                    ?? serviceProvider.GetRequiredService<ISettingsLoader<JsonObject>>();
                var implFactories = serviceProvider.GetRequiredKeyedService<SettingsDataAdapterFactory>(key);
                var dictionary = new Dictionary<ShopSettingType, ISettingsDataAdapter>();
                foreach (var implFactory in implFactories)
                {
                    dictionary.Add(implFactory.Key, implFactory.Value(implFactory.Key, settingsDataService, settingsLoader));
                }
                return dictionary;
            });

        return services;
    }
}