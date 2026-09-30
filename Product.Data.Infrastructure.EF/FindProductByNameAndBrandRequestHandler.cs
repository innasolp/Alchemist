using Alchemist.Product.Data;
using Db.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Product.Data.Infrastructure.EF;

public class FindProductByNameAndBrandRequestHandler(DbContext dbContext) : IRequestHandler<FindProductByNameAndBrandRequest, Alchemist.Product.Data.Product?>
{
    public async Task<Alchemist.Product.Data.Product?> Handle(FindProductByNameAndBrandRequest request, CancellationToken cancellationToken = default)
    {
        var searchBrand = request.Brand.Trim();
        var brands = await dbContext.Set<Brand>().Where(b => Microsoft.EntityFrameworkCore.EF.Functions.Like(b.Name, searchBrand)).ToListAsync(cancellationToken);
        if (brands.Count == 0) return default;

        var searchName = request.Name.Trim();
        var products = await dbContext.Set<Alchemist.Product.Data.Product>().Where(p => Microsoft.EntityFrameworkCore.EF.Functions.Like(p.Name, searchName))
            .ToListAsync(cancellationToken);
        products = [.. products.Where(p => brands.Any(b => b.Id == p.BrandId))];
        if (products.Count > 1)
            throw new EntityWarningException($"multiple products with name {request.Name} and brand {request.Brand}", products.First());
        return products.FirstOrDefault();
            ? throw new EntityWarningException($"multiple products with name {request.Name} and brand {request.Brand}", products.FirstOrDefault())
            : products.FirstOrDefault();
    }
}