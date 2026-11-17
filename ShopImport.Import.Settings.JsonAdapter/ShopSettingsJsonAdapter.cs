using System.Text.Json.Nodes;
using ShopImport.Common;
using Import.Settings.Interfaces;

namespace ShopImport.Import.Settings.JsonAdapter;

public class ShopSettingsJsonAdapter(string jsonFilePath, ISettingsLoader<JsonObject> settingsLoader) : ISettingsAdapter
{
    private readonly string _jsonFilePath = jsonFilePath;
    private readonly ISettingsLoader<JsonObject> _settingsLoader = settingsLoader;

    public async Task<IImportSettings?> GetShopImportSettings(string shopSettingsName, CancellationToken cancellationToken = default)
    {
        var settingsJson = (await _jsonFilePath.ReadFromJsonFileAsync<Dictionary<string, JsonObject>>(cancellationToken: cancellationToken))
            ?.FirstOrDefault(s => s.Key == shopSettingsName).Value;

        return settingsJson != null ? _settingsLoader.Load(settingsJson) : null;
    }

    public async Task<Dictionary<string, IImportSettings>> GetAllShopImportSettings(CancellationToken cancellationToken = default)
    {
        var settingsJsonDict = await _jsonFilePath.ReadFromJsonFileAsync<Dictionary<string, JsonObject>>(cancellationToken: cancellationToken);
        return settingsJsonDict?.ToDictionary(j => j.Key, j => _settingsLoader.Load(j.Value)) ?? [];
    }
}