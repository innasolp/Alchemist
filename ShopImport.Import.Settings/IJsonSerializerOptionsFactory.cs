using System.Text.Json;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace ShopImport.Import.Settings;

public interface IJsonSerializerOptionsFactory
{
  JsonSerializerOptions GetDefaultServiceSerializationOptions<T>()
    where T : IServiceSettings;

  JsonSerializerOptions GetDefaultShopSettingsSerializationOptions<T>()
  where T : IShopSettings;

  JsonSerializerOptions GetDefaultImportSettingsSerializationOptions<T>()
  where T : IImportSettings;
}