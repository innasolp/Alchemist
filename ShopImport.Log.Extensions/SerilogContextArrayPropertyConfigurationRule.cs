using CustomConfigurationProvider.Rules;

namespace ShopImport.Log.Extensions;

internal class SerilogContextArrayPropertyConfigurationRule(string propertyConfigurationKey, string[] values) 
    : CustomArrayRule
{
    protected override bool CheckSection(IDictionary<string, string?> data, string sectionName, string? value)
    {
        return value?.Contains(propertyConfigurationKey, StringComparison.InvariantCultureIgnoreCase) == true;
    }

    protected override string[] GetArray(string? value)
    {
        return values;
    }
}