using Db.Infrastructure;
using Db.Infrastructure.Requests;
using Microsoft.EntityFrameworkCore;

namespace ShopSettings.Data.infrastructure.EF;

public class FindShopSettingsByNameRequestHandler(DbContext dbContext) : IRequestHandler<FindByNameRequest<ShopImport.Product.Data.ShopSettings>, ShopImport.Product.Data.ShopSettings?>
{
    public Task<ShopImport.Product.Data.ShopSettings?> Handle(FindByNameRequest<ShopImport.Product.Data.ShopSettings> request, CancellationToken cancellationToken)
    {
        return dbContext.Set<ShopImport.Product.Data.ShopSettings>()
            .Where(e=>e.Name.Trim().ToUpper() == request.Name.Trim().ToUpper())
            .FirstOrDefaultAsync(cancellationToken);
    }
}