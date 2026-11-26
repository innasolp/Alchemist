using System.Web;
using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;

namespace ShopImport.Catalog.Products.Infrastructure;

internal class SimpleCategoryPaging<TCategory> : CategoryPaging<TCategory>
    where TCategory : class, ICategoryProducts
{
    protected override string PreparePath(string path) => path;

    public override string GetCategoryPagePath(IProductCatalogCategory productCatalogCategory, string pathFormat, PathFormatType pathFormatType, int page, TCategory? category = null)
    {
        return base.GetCategoryPagePath(productCatalogCategory, pathFormat, pathFormatType, page, category);
    }
}

internal class SimpleCategoryPaging : SimpleCategoryPaging<CategoryProducts>
{    
}