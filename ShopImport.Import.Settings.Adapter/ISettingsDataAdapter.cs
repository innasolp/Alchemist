using Import.Settings.Interfaces;

namespace ShopImport.Import.Settings.DataAdapter;

public interface ISettingsDataAdapter : ISettingsAdapter
{
    Task<IImportSettings?> GetShopImportSettings(int shopId, CancellationToken cancellationToken = default);
}
