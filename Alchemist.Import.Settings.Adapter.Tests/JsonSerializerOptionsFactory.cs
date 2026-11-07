using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.DataAdapter.Tests;

internal class TestJsonSerializerOptionsFactory : IJsonSerializerOptionsFactory
{
    JsonSerializerOptions IJsonSerializerOptionsFactory.GetDefaultServiceSerializationOptions<T>()
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
            Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopSettings.Id),
                    nameof(IShopSettings.ParentSettingsId),
                    nameof(IShopSettings.ShopId),
                    nameof(IShopSettings.Name))
            )
        };
    }

    public JsonSerializerOptions GetDefaultShopSettingsServiceSerializationOptions<T>() where T : IShopSettings
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
                Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopImportSettings.Services),
                    nameof(IShopSettings.Id),
                    nameof(IShopSettings.ParentSettingsId),
                    nameof(IShopSettings.ShopId),
                    nameof(IShopSettings.Name)))
        };
    }

    public JsonSerializerOptions GetDefaultImportSettingsSerializationOptions<T>() where T : IImportSettings
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
                Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopImportSettings.Services)))
        };
    }
}