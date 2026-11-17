using ShopImport.Product.Data;
using Db.Infrastructure;

namespace ShopSettings.Data.Infrastructure;

public record GetShopSettingsByShopIdRequest(int ShopId, ShopSettingType SettingType) : IRequest<ShopImport.Product.Data.ShopSettings?>;

public record GetChildSettingsRequest(int ParentSettingsId) : IRequest<List<ShopImport.Product.Data.ShopSettings>>;

public record GetAllParentShopSettingsRequest() : IRequest<List<ShopImport.Product.Data.ShopSettings>>;
