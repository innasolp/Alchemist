using System.Text.Json;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings;

public interface IJsonSerializerOptionsFactory
{
  JsonSerializerOptions GetDefaultServiceSerializationOptions<T>()
    where T : IServiceSettings;

  JsonSerializerOptions GetDefaultShopSettingsServiceSerializationOptions<T>()
  where T : IShopSettings;

  JsonSerializerOptions GetDefaultImportSettingsSerializationOptions<T>()
  where T : IImportSettings;
}