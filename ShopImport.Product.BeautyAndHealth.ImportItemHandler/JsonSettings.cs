using Json.CustomSerialization;
using System.Text.Json.Serialization;

namespace ShopImport.Product.BeautyAndHealth.ImportItemHandler;

internal class JsonSettings : IJsonSettings
{
    private Dictionary<string, IJsonSettings>? _itemJsonSettingsView;
    private Dictionary<string, JsonSettings> _itemJsonSettings = [];

    /// <summary>
    /// Corrected spelling of the typo in IJsonSettings.PropertyNodePathes (interface).
    /// Backward-compatible JSON key is preserved via JsonPropertyName.
    /// </summary>
    [JsonPropertyName("PropertyNodePathes")]
    public Dictionary<string, string[]> PropertyNodePaths { get; set; } = [];

    Dictionary<string, string[]> IJsonSettings.PropertyNodePathes => PropertyNodePaths;

    public Dictionary<string, JsonSettings> ItemJsonSettings
    {
        get => _itemJsonSettings;
        set { _itemJsonSettings = value; _itemJsonSettingsView = null; }
    }

    Dictionary<string, IJsonSettings> IJsonSettings.ItemJsonSettings =>
        _itemJsonSettingsView ??= _itemJsonSettings.ToDictionary(i => i.Key, i => i.Value as IJsonSettings);
}