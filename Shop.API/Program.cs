using ShopImport.Common;
using ShopImport.Log.Extensions;
using ShopImport.Product.Data;
using ShopImport.Product.Data.Postgresql;
using ShopImport.WebApp.Api.Common;
using BackgroundTaskQueue;
using CustomConfigurationProvider;
using CustomJsonConfigurationProvider;
using Db.Infrastructure.EF.Outbox;
using Db.Infrastructure.Messages;
using Http.ErrorHandling;
using Message.SignalR.HubMessage.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Shop.API;
using Shop.Data.Infrastructure.EF;
using Db.Infrastructure.EF;
using Db.Infrastructure.EF.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.SetAppSettingsCustomJsonConfigurationProvider();
builder.Configuration.AddCustomConfigurationRule<CustomJsonConfigurationSource, EnvironmentConfigurationRule>();

var signalRAckEventUrl = builder.Configuration.GetSection("SignalRAckEventUrl").Get<string>();
builder.Services.AddKeyedSignalRMessageHubAcknowledgefulSender(signalRAckEventUrl, signalRAckEventUrl);

var signalREventUrl = builder.Configuration.GetSection("SignalREventUrl").Get<string>();
builder.Services.AddKeyedSignalRHubMessageSender(signalREventUrl, signalREventUrl);

// Add services to the container.

var outboxSupportedEventTypes = builder.Configuration.GetSection("OutboxSupportedEvents").Get<List<SupportedEventType>>();
var savedchangesSupportedEventTypes = builder.Configuration.GetSection("SavedChangesSupportedEvents").Get<List<SupportedEventType>>();

builder.Services.AddAlchemyPostgresContextFactory((sp, options) =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DbContext2"));
    options.AddOutbox(sp, outboxSupportedEventTypes);
    options.AddSaveChangesEventRaising(sp, savedchangesSupportedEventTypes);
});
builder.Services.AddOutboxProcessor<AlchemyContext>(signalRAckEventUrl);
builder.Services.AddUnboundedBackgroundQueue();
builder.Services.AddEntitySavedEventPublisher(signalREventUrl);

builder.Host.AddShopInfrastructure((builder)=>
{
    builder.AddKeyedCallbackBackgroundMessageHandlers(signalRAckEventUrl, signalRAckEventUrl);
    builder.AddKeyedBackgroundMessageHandlers(signalREventUrl, signalREventUrl);
});

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddSwaggerApi();

builder.Services.AddAuthentication("https");

builder.Services.AddBaseControllerInterceptors();

var logger = AddLogging(builder.Configuration, builder.Logging);

builder.Host.UseSerilog(logger);

builder.Services.AddHostedService<ShopBackgroundTaskQueuedHostedService>();

var app = builder.Build();

app.UseAuthentication();

app.UseBaseInterceptors();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
    app.UseApiSwagger();

app.UseHttpsRedirection();

app.UseAuthorization();

app.UseHsts();
app.MapControllers();

app.UseSerilogRequestLogging(options=>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        if (httpContext.Request.Query.Count > 0)
        {
            var queryDict = httpContext.Request.Query.ToDictionary(q => q.Key, q => q.Value.ToString());

            diagnosticContext.Set("QueryParams", queryDict, destructureObjects: true);
        }
    };
});

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    
//if (!app.Environment.EnvironmentName.Equals("Testing", StringComparison.OrdinalIgnoreCase))
//{
    await app.UseAlchemyPostgresqlMigrationWithRedisLockIfAvailableAsync("RedisStore");
//}

await app.UseOutbox<AlchemyContext>();

app.Run();

static Serilog.ILogger AddLogging(IConfiguration configuration, ILoggingBuilder loggingBuilder)
{
    var logPath = $"{Utils.GetAppPath()}/Logs";
    var logContextFile = "log.property.json";
    var serviceName = "ShopImport.Shop.RestAPI";

    var loggerConfiguration = new LoggerConfiguration().ReadFrom.Configuration(configuration);

    loggerConfiguration.AddServiceBaseConfigs(logContextFile, logPath, serviceName);
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/Http", "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware");
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/Http", nameof(GlobalExceptionHandler));
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/{nameof(ShopBackgroundTaskQueuedHostedService)}", nameof(ShopBackgroundTaskQueuedHostedService));

    return loggerConfiguration.SetSerilog(loggingBuilder);
}

public class ShopAPIProgram { }
