using Import.Catalog.Product.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ShopImport.Import.Products.Data;

public static class ProductDataDependencyInjectionExtensions
{
    public static IServiceCollection AddProductDataHandler(this IServiceCollection services)
    {
        return services.AddTransient<IProductItemHandler, ProductDataHandler>();
    }
}
