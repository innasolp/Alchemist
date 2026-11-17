using Db.Infrastructure;

namespace ShopSettings.Data.Infrastructure;

public sealed record SaveShopSettingsCommand(ShopImport.Product.Data.ShopSettings ShopSettings) : ICommand;

public sealed record SaveShopSettingsWithChildrenCommand(ShopImport.Product.Data.ShopSettings ParentShopSettings, IEnumerable<ShopImport.Product.Data.ShopSettings> ChildrenSettings) : ICommand;
