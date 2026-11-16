using System.Text.Json;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Product.Import.Background.Settings;

public static class ShopImportSettingExtension
{
    public static IShopImportSettings ToShopImportSettings(this IImportSettings shopImportSettings, IImportSettingsProvider importSettingsProvider)
    {
        return importSettingsProvider.TryGet<ProductShopImportSettings>(shopImportSettings, out var productShopImportSettings, out var productShopImportSettingsException)
          && !string.IsNullOrEmpty(productShopImportSettings?.ProductUrlFormat)
          ? productShopImportSettings
          : importSettingsProvider.TryGet<CategoryShopImportSettings>(shopImportSettings, out var categoryShopImportSettings, out var categoryShopImportSettingsException)
          && !string.IsNullOrEmpty(categoryShopImportSettings?.CategorySourceUrl)
            ? categoryShopImportSettings
            : throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}"
                        , GetAggregateException([productShopImportSettingsException, categoryShopImportSettingsException]));
    }

    internal static T? ToShopImportSettings<T>(this IShopSettings shopSettings)
    where T : IShopImportSettings
    {
        var model = shopSettings.JsonValue != null
            ? JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString())
            : default;
        return model;
    }

    private static Exception? GetAggregateException(IEnumerable<Exception?> exceptions)
    {
        return exceptions.Any(e => e != null)
        ? new AggregateException(exceptions.Where(ex => ex is not null))
        : null;
    }
}