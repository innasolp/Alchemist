using Import.Catalog.Product.Interfaces;
using Json.CustomSerialization;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace ShopImport.Catalog.Products.Infrastructure;

public class CategoryProducts : JsonItem, ICategoryProducts
{
    private static readonly ReadOnlyDictionary<string, Type> _propertyTypes = new(new Dictionary<string, Type>()
    {
          { nameof(ICategoryProducts.CategoryProductItems), typeof(CategoryProductItem[]) },
          { nameof(ICategoryProducts.TotalCount), typeof(int?) }
    });

    [JsonIgnore]
    public override IReadOnlyDictionary<string, Type> PropertyTypes => _propertyTypes;

    public CategoryProductItem[] CategoryProductItems
    {
        get => GetPropertyValue<CategoryProductItem[]>(nameof(CategoryProductItems));
        set => SetPropertyValue(nameof(CategoryProductItems), value is null ? null : (CategoryProductItem[])value.Clone());
    }

    public int? TotalCount
    {
        get => GetPropertyValue<int?>(nameof(TotalCount));
        set => SetPropertyValue(nameof(TotalCount), value);
    }

    ICategoryProductItem[] ICategoryProducts.CategoryProductItems => CategoryProductItems;
}