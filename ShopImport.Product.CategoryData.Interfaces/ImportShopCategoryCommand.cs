using Db.Infrastructure.Commands;

namespace ShopImport.Product.CategoryData;

public class ImportShopCategoryCommand(CategoryData entity) : Command<CategoryData>(entity) { }