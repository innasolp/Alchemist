using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.Extensions;


internal class JsonSerializerOptionsFactory : IJsonSerializerOptionsFactory
{
    public static JsonSerializerOptions GetDefaultServiceSerializationOptions<T>()
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
            Alchemist.Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopSettings.Id),
                    nameof(IShopSettings.ParentSettingsId),
                    nameof(IShopSettings.ShopId),
                    nameof(IShopSettings.Name))
            )
        };
    }

    public static JsonSerializerOptions GetDefaultShopImportSettingsSerializationOptions<T>()
        where T : IShopImportSettings
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
                Alchemist.Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopImportSettings.Services),
                    nameof(IShopSettings.Id),
                    nameof(IShopSettings.ParentSettingsId),
                    nameof(IShopSettings.ShopId),
                    nameof(IShopSettings.Name)))
        };
    }

    public static JsonSerializerOptions GetDefaultImportSettingsSerializationOptions<T>()
        where T : IImportSettings
    {
        return new JsonSerializerOptions()
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(
                Alchemist.Common.JsonExtensions.IgnorePropertiesForSerialize(typeof(T),
                    nameof(IShopImportSettings.Services)))
        };
    }
}