using Import.Settings.Interfaces;

namespace ShopImport.Import.Settings;

public interface ISettingsAdapter
{
    Task<IImportSettings?> GetShopImportSettings(string shopSettingsName, CancellationToken cancellationToken = default);

    Task<Dictionary<string, IImportSettings>> GetAllShopImportSettings(CancellationToken cancellationToken = default);
}