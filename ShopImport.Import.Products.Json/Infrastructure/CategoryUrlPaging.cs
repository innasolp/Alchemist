using System.Web;
using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CategoryUrlPaging<TCategory> : CategoryPaging<TCategory>
    where TCategory : class, ICategoryProducts
{
    protected override string PreparePath(string path) => HttpUtility.UrlEncode(path);
}

internal class CategoryUrlPaging : CategoryUrlPaging<PagingCategoryProducts>
{    
}