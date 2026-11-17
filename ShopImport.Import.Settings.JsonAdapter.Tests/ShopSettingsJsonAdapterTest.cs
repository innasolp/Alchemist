using System.Text.Json;
using System.Text.Json.Nodes;
using ShopImport.Import.Settings.Test.Model;
using Import.Settings.Interfaces;
using Moq;
using ShopSettings.Interfaces;

namespace ShopImport.Import.Settings.JsonAdapter.Tests;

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

    private void SetupLoad<T>() where T : IImportSettings
        => _settingsLoaderMock.Setup(l => l.Load(It.IsAny<JsonObject>()))
            .Returns((JsonObject json) => JsonSerializer.Deserialize<T>(json.ToString()));

    [Fact]
    public async Task GetAllProductShopImportSettingsSuccessWhenJsonFileIsValid()
    {
        SetupLoad<TestProductShopImportSettings>();

        var shopSettings = (await _productShopSettingsJsonAdapter.GetAllShopImportSettings()).ToDictionary(s => s.Key, s => s.Value as TestShopImportSettings);
        Assert.NotNull(shopSettings);
        Assert.Equal(2, shopSettings.Count());
        Assert.Equal(2, shopSettings.Count(s => s.Value.Type == ShopSettingType.Product));
        Assert.Equal(0, shopSettings.Count(s => s.Value.Type == ShopSettingType.Category));

        var ozonProduct = shopSettings.Where(s => s.Value.Type == ShopSettingType.Product && s.Value.ShopUrl.Contains("ozon", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(ozonProduct.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(ozonProduct.Value);
        var goldAppleProduct = shopSettings.Where(s => s.Value.Type == ShopSettingType.Product
            && s.Value.ShopUrl.Contains("goldapple", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(goldAppleProduct.Value);
        ShopSettingsAsserts.AssertHttpRequestLoaderShopSettings<TestImportServiceSettings>(goldAppleProduct.Value);
    }

    [Fact]
    public async Task GetAllCategoryShopImportSettingsSuccessWhenJsonFileIsValid()
    {
        SetupLoad<TestCategoryShopImportSettings>();

        var allShopImportSettings = await _categoryShopSettingsJsonAdapter.GetAllShopImportSettings();
        var shopSettings = allShopImportSettings.ToDictionary(s => s.Key, s => s.Value as TestShopImportSettings);
        Assert.NotNull(shopSettings);
        Assert.Equal(2, shopSettings.Count);
        Assert.Equal(0, shopSettings.Count(s => s.Value.Type == ShopSettingType.Product));
        Assert.Equal(2, shopSettings.Count(s => s.Value.Type == ShopSettingType.Category));

        var ozonCategories = shopSettings.Where(s => s.Value.Type == ShopSettingType.Category && s.Value.ShopUrl.Contains("ozon", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(ozonCategories.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(ozonCategories.Value);

        var goldAppleCategories = shopSettings.Where(s => s.Value.Type == ShopSettingType.Category &&
            s.Value.ShopUrl.Contains("goldapple", StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
        Assert.NotNull(goldAppleCategories.Value);
        ShopSettingsAsserts.AssertBrowserWebLoaderShopSettings<TestImportServiceSettings>(goldAppleCategories.Value);
    }

    [Fact]
    public async Task GetShopImportSettingsProductsSuccessWhenLoadingFromJsonByValidNames()
    {
        SetupLoad<TestProductShopImportSettings>();

        var shopSettings = await _productShopSettingsJsonAdapter.GetShopImportSettings("Ozon");
        Assert.NotNull(shopSettings);
        var productShopSettings = Assert.IsType<TestProductShopImportSettings>(shopSettings);
        Assert.Contains("ozon", productShopSettings.ShopUrl);
    }

    [Fact]
    public async Task GetShopImportSettingsCategoriessSuccessWhenLoadingFromJsonByValidNames()
    {
        SetupLoad<TestCategoryShopImportSettings>();
        var shopSettings = await _categoryShopSettingsJsonAdapter.GetShopImportSettings("GoldAppleCategories");
        Assert.NotNull(shopSettings);
        var categoryShopSettings = Assert.IsType<TestCategoryShopImportSettings>(shopSettings);
        Assert.Contains("goldapple", categoryShopSettings.ShopUrl);
    }
}
