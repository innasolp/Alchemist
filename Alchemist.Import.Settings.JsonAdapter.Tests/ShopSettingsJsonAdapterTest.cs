using System.Text.Json;
using System.Text.Json.Nodes;
using Alchemist.Import.Settings.Extensions;
using Alchemist.Import.Settings.Test.Model;
using Import.Settings.Interfaces;
using Moq;
using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.JsonAdapter.Tests;

public class ShopSettingsJsonAdapterTest
{
    private readonly ISettingsAdapter _productShopSettingsJsonAdapter;
    private readonly ISettingsAdapter _categoryShopSettingsJsonAdapter;

    private readonly Mock<ISettingsLoader<JsonObject>> _settingsLoaderMock = new();

    public ShopSettingsJsonAdapterTest()
    {
        _productShopSettingsJsonAdapter = new ShopSettingsJsonAdapter("shopProducts.json", _settingsLoaderMock.Object);
        _categoryShopSettingsJsonAdapter = new ShopSettingsJsonAdapter("shopCategories.json", _settingsLoaderMock.Object);
    }

    [Fact]
    public async Task GetAllProductShopImportSettingsSuccessWhenJsonFileIsValid()
    {
        _settingsLoaderMock.Setup(l => l.Load(It.IsAny<JsonObject>())).Returns((JsonObject json) =>
        {
            return JsonSerializer.Deserialize<TestProductShopImportSettings>(json.ToString());
        });

        var shopSettings = (await _productShopSettingsJsonAdapter.GetAllShopImportSettings()).ToDictionary(s => s.Key, s => s.Value as TestShopImportSettings);
        Assert.NotNull(shopSettings);
        Assert.Equal(2, shopSettings.Count());
        Assert.Equal(2, shopSettings.Count(s => s.Value.Type == ShopSettingType.Product));
        Assert.Equal(0, shopSettings.Count(s => s.Value.Type == ShopSettingType.Category));

        var ozonProducts = shopSettings.Where(s => s.Value.Type == ShopSettingType.Product && s.Value.ShopUrl.Contains("ozon", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(ozonProducts.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(ozonProducts.Value);
        Assert.Empty(ozonProducts.Value.Services.Values.OfType<TestImportServiceSettings>()
            .Where(s => !s.Name.IsPrimaryServiceName() && s.ServiceTypeName?.IsPrimaryServiceName() != true));

        var goldAppleProducts = shopSettings.Where(s => s.Value.Type == ShopSettingType.Product
            && s.Value.ShopUrl.Contains("goldapple", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(goldAppleProducts.Value);
        ShopSettingsAsserts.AssertHttpRequestLoaderShopSettings<TestImportServiceSettings>(goldAppleProducts.Value);
        Assert.Empty(goldAppleProducts.Value.Services.Values.OfType<TestImportServiceSettings>().
            Where(s => !s.Name.IsPrimaryServiceName() && s.ServiceTypeName?.IsPrimaryServiceName() != true));
    }

    [Fact]
    public async Task GetAllCategoryShopImportSettingsSuccessWhenJsonFileIsValid()
    {
        _settingsLoaderMock.Setup(l => l.Load(It.IsAny<JsonObject>())).Returns((JsonObject json) =>
        {
            return JsonSerializer.Deserialize<TestCategoryShopImportSettings>(json.ToString());
        });

        var allShopImportSettings = await _categoryShopSettingsJsonAdapter.GetAllShopImportSettings();
        var shopSettings = allShopImportSettings.ToDictionary(s => s.Key, s => s.Value as TestShopImportSettings);
        Assert.NotNull(shopSettings);
        Assert.Equal(2, shopSettings.Count);
        Assert.Equal(0, shopSettings.Count(s => s.Value.Type == ShopSettingType.Product));
        Assert.Equal(2, shopSettings.Count(s => s.Value.Type == ShopSettingType.Category));

        var ozonCategories = shopSettings.Where(s => s.Value.Type == ShopSettingType.Category && s.Value.ShopUrl.Contains("ozon", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(ozonCategories.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(ozonCategories.Value);
        Assert.Equal(3, ozonCategories.Value.Services.Values.OfType<TestImportServiceSettings>().
            Where(s => !s.Name.IsPrimaryServiceName() && s.ServiceTypeName?.IsPrimaryServiceName() != true).Count());

        var goldAppleCategories = shopSettings.Where(s => s.Value.Type == ShopSettingType.Category &&
            s.Value.ShopUrl.Contains("goldapple", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(goldAppleCategories.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(goldAppleCategories.Value);
        Assert.Equal(3, goldAppleCategories.Value.Services.Values.OfType<TestImportServiceSettings>()
            .Where(s => !s.Name.IsPrimaryServiceName() && s.ServiceTypeName?.IsPrimaryServiceName() != true).Count());
    }

    [Fact]
    public async Task GetShopImportSettingsProductsSuccessWhenLoadingFromJsonByValidNames()
    {
        _settingsLoaderMock.Setup(l => l.Load(It.IsAny<JsonObject>())).Returns((JsonObject json) =>
        {
            return JsonSerializer.Deserialize<TestProductShopImportSettings>(json.ToString());
        });

        var shopSettings = await _productShopSettingsJsonAdapter.GetShopImportSettings("Ozon");
        Assert.NotNull(shopSettings);
        var prdouctShopSettings = Assert.IsType<TestProductShopImportSettings>(shopSettings);
        Assert.Contains("ozon", prdouctShopSettings.ShopUrl);
    }

    [Fact]
    public async Task GetShopImportSettingsCategoriessSuccessWhenLoadingFromJsonByValidNames()
    {
        _settingsLoaderMock.Setup(l => l.Load(It.IsAny<JsonObject>())).Returns((JsonObject json) =>
        {
            return JsonSerializer.Deserialize<TestCategoryShopImportSettings>(json.ToString());
        });
        var shopSettings = await _categoryShopSettingsJsonAdapter.GetShopImportSettings("GoldAppleCategories");
        Assert.NotNull(shopSettings);
        var categoryShopSettings = Assert.IsType<TestCategoryShopImportSettings>(shopSettings);
        Assert.Contains("goldapple", categoryShopSettings.ShopUrl);
    }
}
