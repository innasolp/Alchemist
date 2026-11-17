using ShopImport.Common;
using ShopImport.Log.Extensions;
using ShopImport.Product.Data;
using ShopImport.Product.Data.Postgresql;
using ShopImport.Settings.RestAPI;
using BackgroundTaskQueue;
using CustomConfigurationProvider;
using CustomJsonConfigurationProvider;
using Http.ErrorHandling;
using Log.Interceptors;
using Message.SignalR.HubMessage.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Loggers;
using ShopImport.WebApp.Api.Common;
using ShopSettings.Data.infrastructure.EF;
using Db.Infrastructure.EF.Outbox;
using Db.Infrastructure.Messages;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.SetAppSettingsCustomJsonConfigurationProvider();
builder.Configuration.AddCustomConfigurationRule<CustomJsonConfigurationSource, EnvironmentConfigurationRule>();

// Add services to the container.

var supportedEventTypes = builder.Configuration.GetSection("SupportedEvents").Get<List<SupportedEventType>>() ?? new List<SupportedEventType>();

builder.Services.AddAlchemyPostgresContextFactory((sp,options) =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DbContext2"));
    options.AddOutbox(sp, supportedEventTypes);
});
builder.Services.AddOutboxProcessor<AlchemyContext>();
builder.Services.AddUnboundedBackgroundQueue();


builder.Host.AddShopSettingsInfrastructure((builder) => builder.AddCallbackBackgroundMessageHandlers());

var signalRUrl = builder.Configuration.GetSection("SignalRUrl").Get<string>();
builder.Services.AddSignalRMessageHubAcknowledgefulSender(signalRUrl);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddSwaggerApi();

builder.Services.AddAuthentication("https");

builder.Services.AddBaseControllerInterceptors();

var logger = AddLogging(builder.Configuration, builder.Logging);

builder.Host.UseSerilog(logger);

builder.Services.AddHostedService<ShopSettingsBackgroundTaskQueuedHostedService>();

var app = builder.Build();

app.UseBaseInterceptors();

app.UseAuthentication();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
    app.UseApiSwagger();

app.UseHsts();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.UseSerilogRequestLogging();

await app.UseAlchemyPostgresqlMigrationWithRedisLockIfAvailableAsync("RedisStore");

await app.UseOutbox<AlchemyContext>();

app.Run();

static Serilog.ILogger AddLogging(IConfiguration configuration, ILoggingBuilder loggingBuilder)
{
    var logPath = $"{Utils.GetAppPath()}/Logs";
    var logContextFile = "log.property.json";
    var serviceName = "ShopImport.Settings.RestAPI";

    var loggerConfiguration = new LoggerConfiguration().ReadFrom.Configuration(configuration);

    loggerConfiguration.AddServiceBaseConfigs(logContextFile, logPath, serviceName);
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/Http", "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware");
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/Http", nameof(GlobalExceptionHandler));
    loggerConfiguration.AddSourceContextConfig(logContextFile, $"{logPath}/{serviceName}/{nameof(ShopSettingsBackgroundTaskQueuedHostedService)}", nameof(ShopSettingsBackgroundTaskQueuedHostedService));

    return loggerConfiguration.SetSerilog(loggingBuilder);
}

public class SettingsAPIProgram { }