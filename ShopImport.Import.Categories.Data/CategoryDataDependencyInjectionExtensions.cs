namespace ShopImport.Import.Categories.Data;

public static class CategoryDataDependencyInjectionExtensions
{
    public static IServiceCollection AddCategoriesDataHandler(this IServiceCollection services)
    {
        return services.AddTransient<ICategoryItemHandler, CategoriesDataHandler>();
    }
}
