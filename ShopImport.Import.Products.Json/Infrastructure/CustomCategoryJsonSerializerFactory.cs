using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Factory.Interfaces;
using Import.Settings.Interfaces;
using Json.CustomSerialization;

namespace ShopImport.Catalog.Products.Infrastructure;

public abstract class CustomCategoryJsonSerializerFactory<TSerializer, TCategory> : IFactory<IItemSerializer<TCategory>>
where TSerializer : CustomCategoryJsonSerializer<TCategory>
where TCategory : class, ICategoryProducts, IJsonItem, new()
{
    private const string CategoryJsonSettings = "CategoryJsonSettings";

    public IItemSerializer<TCategory> Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
       if(importSettingsProvider.TryGetService<JsonSettings>(importSettings,
            CategoryJsonSettings, out var productCategoryJsonSettings)  && productCategoryJsonSettings != null)
         return CreateSerializer(productCategoryJsonSettings);
         else 
           throw new InvalidOperationException($"No settings {ShopProductsJsonPagingStatefulServiceFactory.ProductServiceOptions} found");
    }

    protected abstract TSerializer CreateSerializer(JsonSettings productCategoryJsonSettings);

    public virtual Type GetServiceType() => typeof(TSerializer);
}