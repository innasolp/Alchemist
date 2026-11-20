using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CategoryItemUrlPaging<TCategory> : CategoryItemPaging<TCategory>
    where TCategory : class, ICategoryProducts, IPagingItem
{
    protected override string PreparePath(string path) => Uri.EscapeDataString(path);
}

internal class CategoryItemUrlPaging : CategoryItemUrlPaging<PagingCategoryProducts>
{}