using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using System.Web;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CategoryUrlPaging <TCategory> : CategoryPaging<TCategory> 
    where TCategory : class, ICategoryProducts
{
    protected override string PreparePath(string path) => HttpUtility.UrlEncode(path);
}