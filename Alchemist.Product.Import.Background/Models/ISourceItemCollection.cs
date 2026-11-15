
namespace Alchemist.Product.Import.Background.Models;

internal interface ISourceItemCollection<Tsource, TSourceItem>
{
    Tsource AddSourceItem(TSourceItem item);
}