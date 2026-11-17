using Import.Settings.Interfaces;

namespace Alchemist.Import.Settings.DataAdapter;

public interface ISettingsDataAdapter : ISettingsAdapter
{
    Task<IImportSettings?> GetShopImportSettings(int shopId, CancellationToken cancellationToken = default);
}
