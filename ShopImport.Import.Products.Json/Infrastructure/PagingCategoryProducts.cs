using Import.Catalog.Product.Interfaces;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace ShopImport.Catalog.Products.Infrastructure;

public class PagingCategoryProducts : CategoryProducts, IPagingItem
{
    private static readonly ReadOnlyDictionary<string, Type> _propertyTypes = new(new Dictionary<string, Type>()
    {
          { nameof(PrevPage), typeof(string) },
          { nameof(NextPage), typeof(string) }
    });

    private ReadOnlyDictionary<string, Type>? _mergedPropertyTypes;

    /// <summary>
    /// Merges derived and base property types with duplicate-safe, cached merge.
    /// </summary>
    [JsonIgnore]
    public override IReadOnlyDictionary<string, Type> PropertyTypes => _mergedPropertyTypes ??= BuildPropertyTypes();

    private ReadOnlyDictionary<string, Type> BuildPropertyTypes()
    {
        var merged = new Dictionary<string, Type>();
        foreach (var kvp in _propertyTypes) merged[kvp.Key] = kvp.Value;
        foreach (var kvp in base.PropertyTypes) merged[kvp.Key] = kvp.Value;
        return new ReadOnlyDictionary<string, Type>(merged);
    }

    /// <param name="urlFormat">URL format string with a single {0} placeholder for the page token.</param>
    /// <param name="item">Ignored — the page token comes from NextPage.</param>
    /// <param name="page">Ignored — the page token comes from NextPage.</param>
    string? IPagingItem.GetNextPageUrl(string urlFormat, string item, int page)
    {
        // item/page are provided by the paging contract but the URL is derived from NextPage.
        if (NextPage is null) return null;
        return string.Format(urlFormat, Uri.EscapeDataString(NextPage));
    }

    /// <param name="urlFormat">URL format string with a single {0} placeholder for the page token.</param>
    /// <param name="item">Ignored — the page token comes from PrevPage.</param>
    /// <param name="page">Ignored — the page token comes from PrevPage.</param>
    string? IPagingItem.GetPageUrl(string urlFormat, string item, int page)
    {
        // item/page are provided by the paging contract but the URL is derived from PrevPage.
        if (PrevPage is null) return null;
        return string.Format(urlFormat, Uri.EscapeDataString(PrevPage));
    }

    public string? PrevPage
    {
        get => GetPropertyValue<string?>(nameof(PrevPage));
        set => SetPropertyValue(nameof(PrevPage), value);
    }

    public string? NextPage
    {
        get => GetPropertyValue<string?>(nameof(NextPage));
        set => SetPropertyValue(nameof(NextPage), value);
    }
}