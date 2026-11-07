
namespace Import.Service.Infrastructure;

internal interface ISourceItemCollection<Tsource, TSourceItem>
{
    Tsource AddSourceItem(TSourceItem item);
}