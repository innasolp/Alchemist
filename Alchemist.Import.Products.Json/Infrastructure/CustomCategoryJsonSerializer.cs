using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Json.CustomSerialization;
using ShopImport.Catalog.Product.JsonPathHandlers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CustomCategoryJsonSerializer<TCategory> : IItemSerializer<TCategory>
    where TCategory : class, ICategoryProducts, IJsonItem, new()
{
    private readonly JsonLoader _categoryJsonLoader;

    public CustomCategoryJsonSerializer(ProductJsonServiceOptions importProductJsonServiceOptions)
    {
        _categoryJsonLoader = new JsonLoader(importProductJsonServiceOptions.CategoryJsonSettings);
        _categoryJsonLoader.AddPathHandler(new PriceJsonPathHandler());
        _categoryJsonLoader.AddPathHandler(new CurrencyJsonPathHandler());
    }

    private static async Task<T?> LoadFromJson<T>(Stream stream, IJsonLoader jsonLoader, CancellationToken cancellationToken = default)
        where T : IJsonItem, new()
    {
        var json = await JsonSerializer.DeserializeAsync<JsonObject>(stream, cancellationToken: cancellationToken);
        var item = new T();
        jsonLoader.LoadFromJson(item, json);
        return item;
    }

    public Task<TCategory?> DeserializeFromStream(Stream stream, CancellationToken cancellationToken = default)
    {
        return LoadFromJson<TCategory>(stream, _categoryJsonLoader, cancellationToken);
    }
}