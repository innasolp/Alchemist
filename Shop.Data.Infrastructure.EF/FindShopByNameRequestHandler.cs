using Db.Infrastructure;
using Db.Infrastructure.Requests;
using Microsoft.EntityFrameworkCore;

namespace Shop.Data.Infrastructure.EF;

public class FindShopByNameRequestHandler(DbContext dbContext) : IRequestHandler<FindByNameRequest<ShopImport.Product.Data.Shop>, ShopImport.Product.Data.Shop?>
{
    public Task<ShopImport.Product.Data.Shop?> Handle(FindByNameRequest<ShopImport.Product.Data.Shop> request, CancellationToken cancellationToken)
    {
        return dbContext.Set<ShopImport.Product.Data.Shop>()
            .Where(e=>e.Name.Trim().ToUpper() == request.Name.Trim().ToUpper())
            .FirstOrDefaultAsync(cancellationToken);
    }
}