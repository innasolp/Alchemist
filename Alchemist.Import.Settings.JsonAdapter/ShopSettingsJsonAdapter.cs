using Alchemist.Common;
using Import.Settings.Interfaces;

namespace Alchemist.Import.Settings.JsonAdapter;

public class ShopSettingsJsonAdapter<TImportSettings>(string jsonFilePath) : ISettingsAdapter
    where TImportSettings : class, IImportSettings
{
    private readonly string _jsonFilePath = jsonFilePath;

    public async Task<IImportSettings?> GetShopImportSettings(string shopSettingsName, CancellationToken cancellationToken = default)
    {
        var shopImportSettings = (await _jsonFilePath.ReadFromJsonFileAsync<Dictionary<string, TImportSettings>>(cancellationToken: cancellationToken))
            ?.FirstOrDefault(s => s.Key == shopSettingsName).Value;

        if (shopImportSettings != null)
            return await Task.FromResult(shopImportSettings);

        return null;
    }

    public async Task<Dictionary<string, TImportSettings>> GetAllShopImportSettings(CancellationToken cancellationToken = default)
    {
        return await _jsonFilePath.ReadFromJsonFileAsync<Dictionary<string, TImportSettings>>(cancellationToken: cancellationToken);
    }

    async Task<Dictionary<string, IImportSettings>> ISettingsAdapter.GetAllShopImportSettings(CancellationToken cancellationToken = default)
    {
        var allShopImportSettings = await GetAllShopImportSettings(cancellationToken);
        return allShopImportSettings.ToDictionary(s => s.Key, s => s.Value as IImportSettings);
    }
}