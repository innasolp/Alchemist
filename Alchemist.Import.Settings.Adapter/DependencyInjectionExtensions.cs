using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ShopSettings.Interfaces;

using SettingsDataAdapterFactory = System.Collections.Generic.IDictionary<ShopSettings.Interfaces.ShopSettingType,
    System.Func<ShopSettings.Interfaces.ShopSettingType,
        ShopSettings.Interfaces.IShopSettingsDataService,
        Alchemist.Import.Settings.IJsonSerializerOptionsFactory,
        Alchemist.Import.Settings.DataAdapter.ISettingsDataAdapter>>;

using SettingsDataAdapterFactoryImpl = System.Collections.Generic.Dictionary<ShopSettings.Interfaces.ShopSettingType,
    System.Func<ShopSettings.Interfaces.ShopSettingType,
        ShopSettings.Interfaces.IShopSettingsDataService,
        Alchemist.Import.Settings.IJsonSerializerOptionsFactory,
        Alchemist.Import.Settings.DataAdapter.ISettingsDataAdapter>>;

namespace Alchemist.Import.Settings.DataAdapter;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddSettingsDataAdapter<TImportSettings, TImportServiceSettings>
        (this IServiceCollection services, ShopSettingType shopSettingType)
        where TImportSettings : class, IImportSettings, IShopSettings, new()
    where TImportServiceSettings : class, IServiceSettings, IShopSettings, new()
    {
        return services.AddSingleton<ISettingsAdapter, SettingsDataAdapter<TImportSettings, TImportServiceSettings>>(
            serviceProvider =>
        {
            var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
            var jsonSerializerOptionsFactory = serviceProvider.GetRequiredService<IJsonSerializerOptionsFactory>();
            return new SettingsDataAdapter<TImportSettings, TImportServiceSettings>(dataService, shopSettingType, jsonSerializerOptionsFactory);
        });
    }

    public static IServiceCollection AddKeyedSettingsDataAdapter<TImportSettings, TImportServiceSettings>
        (this IServiceCollection services, ShopSettingType shopSettingType, object key)
        where TImportSettings : class, IImportSettings, IShopSettings, new()
    where TImportServiceSettings : class, IServiceSettings, IShopSettings, new()
    {
        return services.AddKeyedSingleton<ISettingsAdapter, SettingsDataAdapter<TImportSettings, TImportServiceSettings>>(
            key,
            (serviceProvider, key) =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var jsonSerializerOptionsFactory = serviceProvider.GetRequiredService<IJsonSerializerOptionsFactory>();
                return new SettingsDataAdapter<TImportSettings, TImportServiceSettings>(dataService, shopSettingType, jsonSerializerOptionsFactory);
            });
    }

    public static IServiceCollection AddTypedSettingsDataAdapter<TImportSettings, TImportServiceSettings>
        (this IServiceCollection services, ShopSettingType shopSettingType)
        where TImportSettings : class, IImportSettings, IShopSettings, new()
    where TImportServiceSettings : class, IServiceSettings, IShopSettings, new()
    {
        return services.AddSingleton<ISettingsDataAdapter, SettingsDataAdapter<TImportSettings, TImportServiceSettings>>(
            serviceProvider =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var jsonSerializerOptionsFactory = serviceProvider.GetRequiredService<IJsonSerializerOptionsFactory>();
                return new SettingsDataAdapter<TImportSettings, TImportServiceSettings>(dataService, shopSettingType, jsonSerializerOptionsFactory);
            });
    }

    public static IServiceCollection AddKeyedTypedSettingsDataAdapter<TImportSettings, TImportServiceSettings>
        (this IServiceCollection services, ShopSettingType shopSettingType, object key)
        where TImportSettings : class, IShopImportSettings, IShopSettings, new()
    where TImportServiceSettings : class, IServiceSettings, IShopSettings, new()
    {
        return services.AddKeyedSingleton<ISettingsDataAdapter, SettingsDataAdapter<TImportSettings, TImportServiceSettings>>(
            key,
            (serviceProvider, key) =>
            {
                var dataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var jsonSerializerOptionsFactory = serviceProvider.GetRequiredService<IJsonSerializerOptionsFactory>();
                return new SettingsDataAdapter<TImportSettings, TImportServiceSettings>(dataService, shopSettingType, jsonSerializerOptionsFactory);
            });
    }

    public static IServiceCollection AddSettingsDataAdapterToCollection<TShopImportSettings, TImportServiceSettings>(this IServiceCollection services,
        ShopSettingType shopSettingType, object key)
        where TShopImportSettings : class, IShopImportSettings, IShopSettings, new()
        where TImportServiceSettings : class, IServiceSettings, IShopSettings, new()
    {
        var factoryDictionaryDescriptor = services.FirstOrDefault(sd => sd.IsKeyedService && sd.ServiceKey == key
            && sd.ServiceType == typeof(SettingsDataAdapterFactory));
        var factories = factoryDictionaryDescriptor?.KeyedImplementationInstance as SettingsDataAdapterFactory
            ?? new SettingsDataAdapterFactoryImpl();
        if (factoryDictionaryDescriptor == null)
            services.AddKeyedSingleton(key, factories);

        factories.Add(shopSettingType, (shopSettingType, settingsDataService, jsonSerializerOptionsFactory) =>
                        new SettingsDataAdapter<TShopImportSettings, TImportServiceSettings>(settingsDataService, shopSettingType, jsonSerializerOptionsFactory));

        var adapterDictionaryDescriptor = services.FirstOrDefault(sd => sd.IsKeyedService && sd.ServiceKey == key
            && sd.ServiceType == typeof(IDictionary<ShopSettingType, ISettingsDataAdapter>));
        if (adapterDictionaryDescriptor == null)
            services.AddKeyedSingleton<IDictionary<ShopSettingType, ISettingsDataAdapter>>(key, (serviceProvider, key) =>
            {
                var settingsDataService = serviceProvider.GetRequiredService<IShopSettingsDataService>();
                var jsonSerializerOptionsFactory = serviceProvider.GetRequiredService<IJsonSerializerOptionsFactory>();
                var implFactories = serviceProvider.GetRequiredKeyedService<SettingsDataAdapterFactory>(key);
                var dictionary = new Dictionary<ShopSettingType, ISettingsDataAdapter>();
                foreach (var implFactory in implFactories)
                {
                    dictionary.Add(implFactory.Key, implFactory.Value(implFactory.Key, settingsDataService, jsonSerializerOptionsFactory));
                }
                return dictionary;
            });

        return services;
    }
}