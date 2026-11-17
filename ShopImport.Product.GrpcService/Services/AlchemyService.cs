using ShopImport.Product.Data;
using Db.Infrastructure;
using Db.Infrastructure.Commands;
using Db.Infrastructure.Requests;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using GrpcExtensions.Interception;
using GrpcExtensions.Message;
using Mapster;
using Product.Data.Infrastructure;

using DbFindProductByNameAndBrandRequest = Product.Data.Infrastructure.FindProductByNameAndBrandRequest;
using DbGetCurrencyByCodeRequest = Product.Data.Infrastructure.GetCurrencyByCodeRequest;

namespace ShopImport.Product.GrpcService.Services;

public class ShopImportService(IServiceScopeFactory scopeFactory) : ShopImportGrpcService.ShopImportGrpcServiceBase
{
    public override async Task<ProductTypeReply> CreateProductType(CreateProductTypeRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateProductTypeRequest.Name), "Value is null or empty");

        var productType = new ProductType { Name = request.Name };
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<ProductType>, ProductType>>();
        var created = await commandHandler.Handle(new CreateCommand<ProductType>(productType), context.CancellationToken);
        var reply = created.Adapt<ProductTypeReply>();
        return reply;
    }

    public override async Task<PurposeTypeReply> CreatePurposeType(CreatePurposeTypeRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreatePurposeTypeRequest.Name), "Value is null or empty");

        var purposeType = new PurposeType { Name = request.Name };
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<PurposeType>, PurposeType>>();
        var created = await commandHandler.Handle(new CreateCommand<PurposeType>(purposeType), context.CancellationToken);
        var reply = created.Adapt<PurposeTypeReply>();
        return reply;
    }

    public override async Task<CountryReply> CreateCountry(CreateCountryRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateCountryRequest.Name));

        var country = new Country { Name = request.Name, Transcript = request.Transcript };
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<Country>, Country>>();
        var created = await commandHandler.Handle(new CreateCommand<Country>(country), context.CancellationToken);
        var reply = created.Adapt<CountryReply>();
        return reply;
    }

    public override async Task<BrandReply> CreateBrand(CreateBrandRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateBrandRequest.Name), "Value is null or empty");

        if (request.CountryId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateBrandRequest.CountryId), "Invalid value");

        var brand = new Brand { Name = request.Name, CountryId = (short?)request.CountryId, Comment = request.Comment };
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<Brand>, Brand>>();
        var created = await commandHandler.Handle(new CreateCommand<Brand>(brand), context.CancellationToken);
        var reply = created.Adapt<BrandReply>();
        return reply;
    }

    public override async Task<ComponentReply> CreateComponent(CreateComponentRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateComponentRequest.Name), "Value is null or empty");

        var component = request.Adapt<Component>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<Component>, Component>>();
        var created = await commandHandler.Handle(new CreateCommand<Component>(component), context.CancellationToken);
        var reply = created.Adapt<ComponentReply>();
        return reply;
    }

    public override async Task<ComponentReply> GetComponent(GetByIdInt32Request request, ServerCallContext context)
    {
        if (request.Id <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetByIdInt32Request.Id), "Invalid value");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetByIdRequest<int, Component>, Component>>();
        var component = await requestHandler.Handle(new GetByIdRequest<int, Component>(request.Id), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Component with id={request.Id} not found"));
        var reply = component.Adapt<ComponentReply>();
        return reply;
    }

    public override async Task<ProductReply> CreateProduct(CreateProductRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateProductRequest.Name), "Value is null or empty");

        if (request.ProductTypeId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateProductRequest.ProductTypeId), "InvalidValue");

        var product = request.Adapt<Data.Product>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<Data.Product>, Data.Product>>();
        var created = await commandHandler.Handle(new CreateCommand<Data.Product>(product), context.CancellationToken);
        var reply = created.Adapt<ProductReply>();
        return reply;
    }
    public override async Task<ShopProductReply> CreateShopProduct(CreateShopProductRequest request, ServerCallContext context)
    {
        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateShopProductRequest.ProductId), "InvalidValue");

        if (request.ShopId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateShopProductRequest.ShopId), "InvalidValue");

        var shopProduct = request.Adapt<ShopProduct>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<ShopProduct>, ShopProduct>>();
        var created = await commandHandler.Handle(new CreateCommand<ShopProduct>(shopProduct), context.CancellationToken);
        var reply = created.Adapt<ShopProductReply>();
        return reply;
    }

    public override async Task<ShopProductCategoryReply> AddShopProductCategory(ShopProductCategoryRequest request, ServerCallContext context)
    {
        if (request.ShopProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(ShopProductCategoryRequest.ShopProductId), "InvalidValue");

        if (request.ShopCategoryId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(ShopProductCategoryRequest.ShopCategoryId), "InvalidValue");

        var shopProductCategory = request.Adapt<ShopProductCategory>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<ShopProductCategory>, ShopProductCategory>>();
        var created = await commandHandler.Handle(new CreateCommand<ShopProductCategory>(shopProductCategory), context.CancellationToken);
        var reply = created.Adapt<ShopProductCategoryReply>();
        return reply;
    }

    public override async Task<BoolValue> CheckShopProductCategory(ShopProductCategoryRequest request, ServerCallContext context)
    {
        if (request.ShopProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(ShopProductCategoryRequest.ShopProductId), "InvalidValue");

        if (request.ShopCategoryId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(ShopProductCategoryRequest.ShopCategoryId), "InvalidValue");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<CheckShopProductCategoryRequest, bool>>();
        var result = await requestHandler.Handle(new CheckShopProductCategoryRequest(request.ShopProductId, request.ShopCategoryId), context.CancellationToken);
        return new BoolValue { Value = result };
    }

    public override async Task<ShopProductCategoryListReply> GetShopProductCategories(GetByIdInt64Request request, ServerCallContext context)
    {
        if (request.Id <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetByIdInt64Request.Id), "InvalidValue");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetShopProductCategoriesRequest, List<ShopProductCategory>>>();
        var shopProductCategories = await requestHandler.Handle(new GetShopProductCategoriesRequest(request.Id), context.CancellationToken)
             ?? throw new RpcException(new Status(StatusCode.NotFound, $"categories for shop product with id '{request.Id}' not found"));
        var replyList = await shopProductCategories.ToListReply<ShopProductCategoryListReply, ShopProductCategoryReply, ShopProductCategory>((s) =>
            s.Adapt<ShopProductCategoryReply>());

        return replyList;
    }

    public override async Task<BrandReply> FindBrandByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Brand>, Brand>>();
        var brand = await requestHandler.Handle(new FindByNameRequest<Brand>(request.Name), context.CancellationToken)
                 ?? throw new RpcException(new Status(StatusCode.NotFound, $"Brand with name '{request.Name}' not found"));

        return brand.Adapt<BrandReply>();
    }

    public override async Task<ComponentReply> FindComponentByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Component>, Component>>();
        var component = await requestHandler.Handle(new FindByNameRequest<Component>(request.Name), context.CancellationToken)
                ?? throw new RpcException(new Status(StatusCode.NotFound, $"Component with name '{request.Name}' not found"));

        var reply = component.Adapt<ComponentReply>();
        return reply;
    }

    public override async Task<CountryReply> FindCountryByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Country>, Country>>();
        var country = await requestHandler.Handle(new FindByNameRequest<Country>(request.Name), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Country with name '{request.Name}' not found"));

        return country.Adapt<CountryReply>();
    }

    public override async Task<ProductReply> FindProductByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Data.Product>, Data.Product>>();
        var product = await requestHandler.Handle(new FindByNameRequest<Data.Product>(request.Name), context.CancellationToken)
               ?? throw new RpcException(new Status(StatusCode.NotFound, $"Product with name '{request.Name}' not found"));

        var reply = product.Adapt<ProductReply>();
        return reply;
    }

    public override async Task<ProductReply> FindProductByNameAndBrand(FindProductByNameAndBrandRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindProductByNameAndBrandRequest.Name));

        if (string.IsNullOrEmpty(request.Brand))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindProductByNameAndBrandRequest.Brand));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<DbFindProductByNameAndBrandRequest, Data.Product>>();
        var product = await requestHandler.Handle(new DbFindProductByNameAndBrandRequest(request.Name, request.Brand), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Product with name '{request.Name}' and brand {request.Brand} not found"));
        var reply = product.Adapt<ProductReply>();
        return reply;
    }

    public override async Task<ProductTypeReply> FindProductTypeByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Data.ProductType>, Data.ProductType>>();
        var productType = await requestHandler.Handle(new FindByNameRequest<ProductType>(request.Name), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Product type with name '{request.Name}' not found"));
        return productType.Adapt<ProductTypeReply>();
    }

    public override async Task<PurposeTypeReply> FindPurposeTypeByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<PurposeType>, PurposeType>>();
        var purposeType = await requestHandler.Handle(new FindByNameRequest<PurposeType>(request.Name), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Purpose type with name '{request.Name}' not found"));
        return purposeType.Adapt<PurposeTypeReply>();
    }

    public override async Task<ShopProductReply> GetShopProductByShopIdAndApiUrl(GetShopProductByShopIdAndApiUrlRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.ApiUrl))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndApiUrlRequest.ApiUrl), "Value is null or empty");

        if (request.ShopId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndApiUrlRequest.ShopId), "Invalid value");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetShopProductByShopAndItemUrlRequest, ShopProduct>>();
        var shopProduct = await requestHandler.Handle(new GetShopProductByShopAndItemUrlRequest(request.ShopId, request.ApiUrl), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "ShopProduct not found"));
        var reply = shopProduct.Adapt<ShopProductReply>();
        return reply;
    }

    public override async Task<ShopProductReply> GetShopProductByShopIdAndItemId(GetShopProductByShopIdAndItemIdRequest request, ServerCallContext context)
    {
        if (request.ShopId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndItemIdRequest.ShopId), "Invalid value");

        if (string.IsNullOrEmpty(request.ItemId))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndItemIdRequest.ItemId), "Value is null or empty");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetShopProductByShopAndItemIdRequest, ShopProduct>>();
        var shopProduct = await requestHandler.Handle(new GetShopProductByShopAndItemIdRequest(request.ShopId, request.ItemId), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "ShopProduct not found"));
        var reply = shopProduct.Adapt<ShopProductReply>();
        return reply;
    }

    public override async Task<ShopProductReply> GetShopProductByShopIdAndProductId(GetShopProductByShopIdAndProductIdRequest request, ServerCallContext context)
    {
        if (request.ShopId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndProductIdRequest.ShopId), "InvalidValue");

        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetShopProductByShopIdAndProductIdRequest.ProductId), "InvalidValue");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetShopProductByShopAndProductIdRequest, ShopProduct>>();
        var shopProduct = await requestHandler.Handle(new GetShopProductByShopAndProductIdRequest(request.ShopId, request.ProductId), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "ShopProduct not found"));
        var reply = shopProduct.Adapt<ShopProductReply>();
        return reply;
    }

    public override async Task<ProductComponentReply> SetProductComponent(SetProductComponentRequest request, ServerCallContext context)
    {
        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(SetProductComponentRequest.ProductId), "Invalid value");

        if (request.ComponentId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(SetProductComponentRequest.ComponentId), "Invalid value");

        if (request.SequalNumber <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(SetProductComponentRequest.SequalNumber), "Invalid value");

        var productComponent = request.Adapt<ProductComponent>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<SetProductComponentCommand>>();
        await commandHandler.Handle(new SetProductComponentCommand(productComponent), context.CancellationToken);
        var reply = productComponent.Adapt<ProductComponentReply>();
        return reply;
    }

    public override async Task<ShopProductReply> UpdateShopProduct(UpdateShopProductRequest request, ServerCallContext context)
    {
        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductRequest.ProductId), "Invalid value");

        if (request.ShopId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductRequest.ShopId), "Invalid value");

        if (string.IsNullOrEmpty(request.ItemId))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductRequest.ItemId), "Value is null or empty");

        if (string.IsNullOrEmpty(request.ApiUrl))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductRequest.ApiUrl), "Value is null or empty");

        var shopProduct = request.Adapt<ShopProduct>();
        shopProduct.Id = request.Id;
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<UpdateCommand<ShopProduct>>>();
        await commandHandler.Handle(new UpdateCommand<ShopProduct>(shopProduct), context.CancellationToken);
        var reply = shopProduct.Adapt<ShopProductReply>();
        return reply;
    }

    public override async Task<CurrencyReply> GetCurrencyByName(FindByNameRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(FindByNameRequest.Name));

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<FindByNameRequest<Currency>, Currency>>();
        var currency = await requestHandler.Handle(new FindByNameRequest<Currency>(request.Name), context.CancellationToken)
             ?? throw new RpcException(new Status(StatusCode.NotFound, $"Currency type with name '{request.Name}' not found"));
        var reply = currency.Adapt<CurrencyReply>();
        return reply;
    }

    public override async Task<CurrencyReply> GetCurrencyByCode(GetCurrencyByCodeRequest request, ServerCallContext context)
    {
        if (request.Code <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetCurrencyByCodeRequest.Code), "Invalid value");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<DbGetCurrencyByCodeRequest, Currency>>();
        var currency = await requestHandler.Handle(new DbGetCurrencyByCodeRequest((short)request.Code), context.CancellationToken)
             ?? throw new RpcException(new Status(StatusCode.NotFound, $"Currency type with code '{request.Code}' not found"));
        var reply = currency.Adapt<CurrencyReply>();
        return reply;
    }

    public override async Task<CurrencyReply> CreateCurrency(CreateCurrencyRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Name))
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateCurrencyRequest.Name));

        var currency = request.Adapt<Currency>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<Currency>, Currency>>();
        var created = await commandHandler.Handle(new CreateCommand<Currency>(currency), context.CancellationToken);
        var reply = created.Adapt<CurrencyReply>();
        return reply;
    }

    public override async Task<ShopProductPriceReply> CreateShopProductPrice(CreateShopProductPriceRequest request, ServerCallContext context)
    {
        if (request.ShopProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateShopProductPriceRequest.ShopProductId), "Invalid value");

        if (request.Price <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(CreateShopProductPriceRequest.Price), "Invalid value");

        var shopProductPrice = request.Adapt<ShopProductPrice>();
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<CreateCommand<ShopProductPrice>, ShopProductPrice>>();
        var created = await commandHandler.Handle(new CreateCommand<ShopProductPrice>(shopProductPrice), context.CancellationToken);
        var reply = created.Adapt<ShopProductPriceReply>();
        return reply;
    }

    public override async Task<ShopProductPriceReply> UpdateShopProductPrice(UpdateShopProductPriceRequest request, ServerCallContext context)
    {
        if (request.ShopProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductPriceRequest.ShopProductId), "Invalid value");

        if (request.Price <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(UpdateShopProductPriceRequest.Price), "Invalid value");

        var shopProductPrice = request.Adapt<ShopProductPrice>();
        shopProductPrice.Id = request.Id;
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<UpdateCommand<ShopProductPrice>>>();
        await commandHandler.Handle(new UpdateCommand<ShopProductPrice>(shopProductPrice), context.CancellationToken);
        return shopProductPrice.Adapt<ShopProductPriceReply>();
    }

    public override async Task<ShopProductPriceReply> GetShopProductPrice(GetByIdInt64Request request, ServerCallContext context)
    {
        if (request.Id <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetByIdInt64Request.Id), "Invalid value");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetByIdRequest<long, ShopProductPrice>, ShopProductPrice>>();
        var shopProductPrice = await requestHandler.Handle(new GetByIdRequest<long, ShopProductPrice>(request.Id), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Shop product price id={request.Id}' not found")); ;
        var reply = shopProductPrice.Adapt<ShopProductPriceReply>();
        return reply;
    }

    public override async Task<PurposeTypeListReply> GetProductPurposes(GetProductPurposesRequest request, ServerCallContext context)
    {
        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(GetProductPurposesRequest.ProductId), "Invalid value");

        var requestHandler = context.GetHttpContext().RequestServices.GetRequiredService<IRequestHandler<GetProductPurposeTypesRequest, List<PurposeType>>>();
        var purposeTypes = await requestHandler.Handle(new GetProductPurposeTypesRequest(request.ProductId), context.CancellationToken);

        var reply = await purposeTypes.ToListReply<PurposeTypeListReply, PurposeTypeReply, PurposeType>(
            (purpose) => new PurposeTypeReply { Id = purpose.Id, Name = purpose.Name }
        );

        return reply;
    }

    public override async Task<ProductPurposeReply> SetProductPurpose(SetProductPurposeRequest request, ServerCallContext context)
    {
        if (request.ProductId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(SetProductPurposeRequest.ProductId), "Invalid value");

        if (request.PurposeTypeId <= 0)
            throw GrpcStatuses.GetBadRequestRpcException(nameof(SetProductPurposeRequest.PurposeTypeId), "Invalid value");

        var productPurpose = new ProductPurpose { ProductId = request.ProductId, PurposeTypeId = (short)request.PurposeTypeId };
        var commandHandler = context.GetHttpContext().RequestServices.GetRequiredService<ICommandHandler<SetProductPurposeCommand>>();
        await commandHandler.Handle(new SetProductPurposeCommand(productPurpose), context.CancellationToken);
        var reply = productPurpose.Adapt<ProductPurposeReply>();

        return reply;
    }
}