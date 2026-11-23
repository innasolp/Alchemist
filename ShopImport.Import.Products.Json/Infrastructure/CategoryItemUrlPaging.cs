using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using System.Web;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CategoryItemUrlPaging<TCategory> : CategoryItemPaging<TCategory>
    where TCategory : class, ICategoryProducts, IPagingItem
{
    protected override string PreparePath(string path) => HttpUtility.UrlEncode(path);
}

internal class CategoryItemUrlPaging : CategoryItemUrlPaging<PagingCategoryProducts>
{}