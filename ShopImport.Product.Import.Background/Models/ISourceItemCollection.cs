
namespace ShopImport.Product.Import.Background.Models;

internal interface ISourceItemCollection<TSource, TSourceItem>
{
    TSource AddSourceItem(TSourceItem item);
}