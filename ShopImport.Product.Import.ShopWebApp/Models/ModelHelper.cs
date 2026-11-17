using ShopImport.Exceptions;

namespace ShopImport.Product.ShopWebApp.Models;

internal static class ModelHelper
{
    public static ShopModel? GetSelectedShop(IEnumerable<ShopModel> shops, int? selectedShopId = null)
    {
        if (selectedShopId == null)
            return shops.FirstOrDefault();

        if (selectedShopId == 0)
            return null;

        return
            shops.FirstOrDefault(s => s.Id == selectedShopId) ??
            throw new NotFoundException($"Shop with id={selectedShopId} not found.");            
    }

    public static IEnumerable<ShopItemModel> GetShopItemModels(IEnumerable<ShopModel> shops, 
        int? selectedShopId = null,
        string shopRefFormat = "/Shop/{0}")
    {        
        return shops.Select(s => new ShopItemModel
        {
            Id = s.Id,
            ShopName = s.Name,
            IsSelected = s.Id == selectedShopId,
            HRef = string.Format(shopRefFormat, s.Id)
        });
    }
}
