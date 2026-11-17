using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using System.Text.Json;

namespace ShopImport.Catalog.Products.Infrastructure;

public class SimpleCategoryJsonSerializer<TCategory> : IItemSerializer<TCategory>
    where TCategory : class, ICategoryProducts
{
    public async Task<TCategory?> DeserializeFromStream(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return await JsonSerializer.DeserializeAsync<TCategory>(stream, cancellationToken: cancellationToken);
    }
}