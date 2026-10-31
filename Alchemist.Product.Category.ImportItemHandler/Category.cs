using Import.TreeItem;
using System.Collections;
using TreeItem = Import.TreeItem.TreeItem;

namespace Alchemist.Product.Category.ImportItemHandler;

internal class Category : TreeItem
{
    private readonly List<Category> _children = [];

    protected override IList Children => _children;

    private Category? _parent;

    protected override TreeItem? ItemParent { get => _parent; set => _parent = value as Category; }

    public string? Description { get; private set; }

    protected override void SetProperties<TElement>(TElement element, IReadOnlyDictionary<string, PropertyPath> propertyPaths, IElementHelper<TElement> elementHelper)
    {
        if (propertyPaths.TryGetValue(nameof(Description), out var descriptionPath)
            && TryGetProperty(element, descriptionPath, elementHelper.GetString, elementHelper, out var description))
        {
            Description = description;
        }
    }
}