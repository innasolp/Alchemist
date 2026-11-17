using Autofac;
using Autofac.Extensions.DependencyInjection;
using Db.Infrastructure;
using Microsoft.Extensions.Hosting;
using Shop.Import.Common;

namespace ShopImport.Product.BeautyAndHealth.Commands;

public static class AutofacExtensions
{
    public static IHostBuilder AddBeautyAndHealthImportInfrastructure(this IHostBuilder hostBuilder)       
    {  
        hostBuilder.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        return hostBuilder.ConfigureContainer<ContainerBuilder>((builderContext, builder) =>
        {
            builder.RegisterModule<ShopImportModule>();

            var assembly = typeof(ImportBeautyAndHealthProductCommandHandler).Assembly;

            builder.RegisterAssemblyTypes(assembly)
                .AsClosedTypesOf(typeof(ICommandHandler<,>))
                .InstancePerLifetimeScope();

            builder.RegisterAssemblyTypes(assembly)
            .Where(t => t.Name.EndsWith("RequestHandler"))
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
        });
    }
}