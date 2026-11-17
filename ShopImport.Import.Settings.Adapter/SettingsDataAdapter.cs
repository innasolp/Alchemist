using Import.Settings.Interfaces;
using ShopSettings.Interfaces;
using System.Text.Json.Nodes;

namespace ShopImport.Import.Settings.DataAdapter;

public class SettingsDataAdapter(
    IShopSettingsDataService shopSettingsDataService,
    ISettingsLoader<JsonObject> settingsLoader,
    ShopSettingType shopSettingType)
    : ISettingsDataAdapter
{
    private readonly IShopSettingsDataService _shopSettingsDataService = shopSettingsDataService;

    private readonly ISettingsLoader<JsonObject> _settingsLoader = settingsLoader;

    private readonly ShopSettingType _shopSettingType = shopSettingType;

    public async Task<IImportSettings?> GetShopImportSettings(int shopId, CancellationToken cancellationToken = default)
    {
        var shopSettings = await _shopSettingsDataService.GetShopSettings(shopId, _shopSettingType, cancellationToken);
        if (shopSettings == null) return null;
        var services = await _shopSettingsDataService.GetChildSettings(shopSettings.Id, cancellationToken);
        return GetShopImportSettings(shopSettings, services);
    }

    public async Task<IImportSettings?> GetShopImportSettings(string shopSettingsName, CancellationToken cancellationToken = default)
    {
        var shopSettings = await _shopSettingsDataService.GetShopSettings(shopSettingsName, cancellationToken);
        if (shopSettings == null) return null;
        var services = await _shopSettingsDataService.GetChildSettings(shopSettings.Id, cancellationToken);
        return GetShopImportSettings(shopSettings, services);
    }

    private IImportSettings GetShopImportSettings(IShopSettings shopSettings, IEnumerable<IShopSettings> services)
    {
        var settingsJson = !string.IsNullOrWhiteSpace(shopSettings.JsonValue)
       ? JsonNode.Parse(shopSettings.JsonValue)?.AsObject() ?? []
       : [];

        var servicesArray = new JsonObject();

        foreach (var service in services)
        {
            JsonObject serviceJson = !string.IsNullOrWhiteSpace(service.JsonValue)
                ? JsonNode.Parse(service.JsonValue)?.AsObject() ?? []
                : [];

            servicesArray[service.Name] = serviceJson;
        }

        settingsJson[nameof(IImportSettings.Services)] = servicesArray;

        return _settingsLoader.Load(settingsJson);
    }

    public async Task<Dictionary<string, IImportSettings>> GetAllShopImportSettings(CancellationToken cancellationToken = default)
    {
        var allParents = await _shopSettingsDataService.GetAllParentShopSettings(cancellationToken);
        var allShopImportSettings = new Dictionary<string, IImportSettings>();
        foreach (var shopSettings in allParents)
        {
            var services = await _shopSettingsDataService.GetChildSettings(shopSettings.Id, cancellationToken);
            var shopImportSettings = GetShopImportSettings(shopSettings, services);

            if (shopImportSettings != null)
                allShopImportSettings.Add(shopSettings.Name, shopImportSettings);
        }
        return allShopImportSettings;
    }
}