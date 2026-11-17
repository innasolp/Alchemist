using Db.Infrastructure.Commands;

namespace ShopImport.Product.BeautyAndHealth;

public class ImportBeautyAndHealthProductCommand(BeautyAndHealthProductData entity) : Command<BeautyAndHealthProductData>(entity) 
{ }