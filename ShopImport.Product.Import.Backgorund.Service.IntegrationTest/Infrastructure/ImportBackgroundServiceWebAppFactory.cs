using ShopImport.Import.Settings;
using ShopImport.Import.Settings.DataAdapter;
using ShopImport.Product.Import.Background;
using ShopImport.Settings.RestAPIClient;
using ShopImport.Test.DBApiWebAppFactory.Configuration;
using ShopImport.Test.Host.Interfaces;
using ShopImport.Test.Log;
using ShopImport.Test.RabbitMQ;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.SettingsAPIFactory;
using ShopImport.Test.ShopApiFactory;
using ShopImport.Test.SignalRWebAppFactory;
using BackgroundTaskQueue;
using Hangfire.AggregateJobs.ChildJobStorages;
using Import.Catalog.Category.Interfaces;
using Import.Factory.Interfaces;
using CategoryItem = Import.Catalog.Category.Interfaces.Category;
using Import.Interfaces;
using Import.Settings.Interfaces;
using Message.Interfaces;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;
using Shop.API.Client;
using Shop.Interfaces;
using ShopSettings.Interfaces;
using Test.PostgresqlTestContainer;
using Test.RedisTestContainer;
using WebLoader.Playwright.ChromiumPatchright;
using ShopImport.WebLoaderService;

namespace ShopImport.Product.Import.Background.Service.IntegrationTest.Infrastructure;

public class ImportBackgroundServiceWebAppFactory : TestWebAppFactory<ImportBackgroundServiceProgram>, ILoggedContext, IAsyncLifetime, IWebHostConfigure
{
    private readonly string _dataBase;
    private readonly int _shopAPIHttpPort;
    private readonly int _shopAPIHttpsPort;
    private readonly int _settingsAPIHttpPort;
    private readonly int _settingsAPIHttpsPort;
    private readonly int _defaultRedisIndex;

    private readonly PostgresqlTestDbContainer _postgresTestDbContainer;

    private readonly RedisTestDbContainer _redisContainer;

    private readonly SettingsApiConfigurationWebAppFactory<PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper> _settingsAPIWebAppFactory;

    private readonly ShopApiConfigurationWebAppFactory<PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper> _shopAPIWebAppFactory;

    private readonly SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext> _signalRApplicationFactory;

    private readonly TestWebAppKestrelFactory<BrowserServiceProgramm> _browserServiceFactory;

    private readonly IMessageTestHost _importItemsHost = new RabbitMQTestHost();

    private readonly DbConfigurationContainerWebAppInterceptor<AggregateJobDbContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper> _childJobDbInterceptor;

    private IConfiguration? _configuration;

    public FixtureLoggerFactoryContext FixtureLoggingContext { get; } = new FixtureLoggerFactoryContext();

    FixtureLogContext ILoggedContext.FixtureLoggingContext => FixtureLoggingContext;

    public FixtureLoggerFactoryContext? SettingsApiFixtureLoggingContext => _settingsAPIWebAppFactory?.FixtureLoggingContext;

    public FixtureLoggerFactoryContext? ShopApiFixtureLoggingContext => _shopAPIWebAppFactory?.FixtureLoggingContext;

    public TestServer SignalRTestServer => _signalRApplicationFactory.Server;

    public HttpClient? ShopSettingsApiClient { get; private set; }

    public HttpClient? ShopApiClient { get; private set; }


    private Action<IHost>? _configureHost;

    event Action<IHost> IWebHostConfigure.ConfigureHost
    {
        add
        {
            _configureHost += value;
        }
        remove
        {
            _configureHost -= value;
        }
    }

    public ImportBackgroundServiceWebAppFactory(
        PostgresqlTestDbContainer postgresTestDbContainer,
        RedisTestDbContainer redisTestDbContainer,
        string dataBaseSection,
        int shopAPIHttpPort, int shopAPIHttpsPort,
        int settingsAPIHttpPort, int settingsAPIHttpsPort,
        int browserServiceHttpPort, int browserServiceHttpsPort,
        int defaultRedisIndex = 1,
        string childjobstorage = "childjobstorage") : base()
    {
        _postgresTestDbContainer = postgresTestDbContainer;
        _redisContainer = redisTestDbContainer;

        _shopAPIHttpPort = shopAPIHttpPort;
        _shopAPIHttpsPort = shopAPIHttpsPort;
        _settingsAPIHttpPort = settingsAPIHttpPort;
        _settingsAPIHttpsPort = settingsAPIHttpsPort;
        _defaultRedisIndex = defaultRedisIndex;

        var settings = new ConfigurationBuilder()
              .AddJsonFile("appsettings.json")
              .Build();

        _dataBase = settings.GetSection(dataBaseSection).Get<string>() ?? "test_ci_db";

        _signalRApplicationFactory = new SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext>();
        _signalRApplicationFactory.CreateClient();

        _browserServiceFactory = new TestWebAppKestrelFactory<BrowserServiceProgramm>(browserServiceHttpPort, browserServiceHttpsPort);

        _shopAPIWebAppFactory = new ShopApiConfigurationWebAppFactory<PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper>
            ("ConnectionStrings:DbContext2", _dataBase, 5432, "postgres", "P@ssw0rd", _shopAPIHttpPort, _shopAPIHttpsPort, _signalRApplicationFactory.Server, _postgresTestDbContainer);

        _settingsAPIWebAppFactory = new SettingsApiConfigurationWebAppFactory<PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper>
            ("ConnectionStrings:DbContext2", _dataBase, 5432, "postgres", "P@ssw0rd", _settingsAPIHttpPort, _settingsAPIHttpsPort, _signalRApplicationFactory.Server, _postgresTestDbContainer);

        _childJobDbInterceptor = new DbConfigurationContainerWebAppInterceptor<AggregateJobDbContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper>(
            this,
            this,
            "ConnectionStrings:ChildJobStoragePostgres",
            childjobstorage,
            "pguser",
            "p@ssw0rd",
            5432,
            _postgresTestDbContainer);
    }

    public IMessageReceiver CreateImportItemReceiver()
    {
        return _importItemsHost.CreateSubscriber(Services,
            _configuration?.GetSection("RabbitMqExchangeOptions:ExchangeName")?.Get<string>(),
            _configuration?.GetSection("RabbitMqQueueOptions:Name")?.Get<string>());
    }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        FixtureLoggingContext.ConfigureServices(services);

        _configuration = context.Configuration;

        ShopApiClient = _shopAPIWebAppFactory.CreateClient();
        services.InterceptImplementation<IShopDataService, ShopApiClient>(new ShopApiClient(ShopApiClient));

        ShopSettingsApiClient = _settingsAPIWebAppFactory.CreateClient();
        services.InterceptImplementation<IShopSettingsDataService, SettingsAPIClient>(new SettingsAPIClient(ShopSettingsApiClient));

        services.InterceptImplementation<ILoaderServiceFactory<LoadData<ImportRequestOptions>>, WebLoaderServiceFactory>
            ((services) => services.AddWebLoaderServiceFactory<ChromiumPatchrightWebLoaderFactory>("ShopUrl", _browserServiceFactory.ServerAddress));

        services.RemoveImplementations<ISettingsAdapter>(typeof(SettingsDataAdapter));

        ReplaceImportServiceFactoriesWithMocks(
            services,
            context.Configuration.GetValue<int?>("IntegrationTest:CategoryItemDelayMilliseconds") is int delay
                ? TimeSpan.FromMilliseconds(Math.Max(delay, 0))
                : TimeSpan.FromMilliseconds(100));

        var joinableTaskFactory = new Microsoft.VisualStudio.Threading.JoinableTaskFactory(new Microsoft.VisualStudio.Threading.JoinableTaskContext());
        joinableTaskFactory.Run(async () =>
        {
            await _importItemsHost.Start();
        });

        services.SetRabbitMqSender("importqueue",
            _importItemsHost.Uri,
            context.Configuration.GetSection("RabbitMqExchangeOptions:ExchangeName").Get<string>());

        services.SetSignalRHubTestSender(BeautyAndHealth.ImportItemHandler.ServiceKeys.ImportProductMessageSenderKey, _signalRApplicationFactory.Server, "import");
        services.SetSignalRHubTestSender(Category.ImportItemHandler.ServiceKeys.ImportCategoryMessageSenderKey, _signalRApplicationFactory.Server, "import");
        services.SetSignalRHubTestReceiver(ShopImportWorkerKeys.EventMessageReceiverKey, _signalRApplicationFactory.Server, "events");
        services.SetSignalRHubTestAckReceiver(ShopImportWorkerKeys.AckEventMessageReceiverKey, _signalRApplicationFactory.Server, "ackevents");
        services.SetSignalRHubTestSender(ShopImportWorkerKeys.EventMessageSenderKey, _signalRApplicationFactory.Server, "events");
    }

    public async Task InitializeAsync()
    {
        await _shopAPIWebAppFactory.InitializeAsync();

        await _settingsAPIWebAppFactory.InitializeAsync();

        await _childJobDbInterceptor.InitializeAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await (_settingsAPIWebAppFactory as IAsyncLifetime).DisposeAsync();

        await (_shopAPIWebAppFactory as IAsyncLifetime).DisposeAsync();

        await _childJobDbInterceptor.DisposeAsync();

        // Эти хосты (SignalR-хаб, браузер-сервис) и основной хост импорт-сервиса
        // также должны останавливаться, иначе они переживают тест и мешают
        // последующим тестам в той же коллекции (порты, общий Redis/БД, статическое
        // состояние SignalR-хаба).
        await _signalRApplicationFactory.DisposeAsync();

        await _browserServiceFactory.DisposeAsync();

        await base.DisposeAsync();
    }

    protected override void ConfigureApp(WebHostBuilderContext context, IConfigurationBuilder config)
    {
        context.Configuration["ConnectionStrings:ServicesStoreRedis"] = _redisContainer.BuildConnectionString(_defaultRedisIndex.ToString(), -1);

        base.ConfigureApp(context, config);
    }

    public Task ResetDatabaseIfAvailableAsync()
    {
        return _childJobDbInterceptor.ResetDatabaseIfAvailableAsync();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        _configureHost?.Invoke(host);

        return host;
    }

    /// <summary>
    /// Заменяет реальные фабрики импорт-сервисов на моки, которые в <see cref="IServiceFactory.Create"/>
    /// возвращают <see cref="Mock{T}.Object"/> для <see cref="IService"/>.
    /// Благодаря этому в интеграционных тестах не создаются реальные ProductService/CategoryService
    /// и не запускаются реальные сайты из настроек (ImportSettings/shopProducts.json, shopCategories.json).
    /// Старт мок-сервиса вызывает тестовый <see cref="ICategoryItemHandler{TCategory}"/>
    /// (наследник QueueItemHandler), который ставит объект в очередь, и он отправляется через
    /// IMessageSender и принимается importReceiver в тесте.
    /// </summary>
    private static void ReplaceImportServiceFactoriesWithMocks(IServiceCollection services, TimeSpan categoryItemDelay)
    {
        services.RemoveAll<IServiceFactory>();

        services.AddScoped<IServiceFactory>(sp => CreateServiceFactoryMock(sp, typeof(ShopProductsJsonStatefulService), handleItem: false, categoryItemDelay));
        services.AddScoped<IServiceFactory>(sp => CreateServiceFactoryMock(sp, typeof(ShopProductsJsonPagingStatefulService), handleItem: false, categoryItemDelay));
        services.AddScoped<IServiceFactory>(sp => CreateServiceFactoryMock(sp, typeof(CategoryService), handleItem: true, categoryItemDelay));
    }

    private static IServiceFactory CreateServiceFactoryMock(IServiceProvider serviceProvider, Type serviceType, bool handleItem, TimeSpan categoryItemDelay)
    {
        var factoryMock = new Mock<IServiceFactory>();
        factoryMock.Setup(f => f.GetServiceType()).Returns(serviceType);
        factoryMock
            .Setup(f => f.Create(
                It.IsAny<string>(),
                It.IsAny<IImportSource>(),
                It.IsAny<IImportSettingsProvider>(),
                It.IsAny<IImportSettings>()))
            .Returns((string name, IImportSource source, IImportSettingsProvider settingsProvider, IImportSettings settings) =>
            {
                // Connected изначально false, чтобы StartServiceCommandHandler/Hangfire реально вызвали Start().
                var connected = false;

                var serviceMock = new Mock<IService>();
                serviceMock.SetupGet(s => s.Name).Returns(name);
                serviceMock.SetupGet(s => s.Connected).Returns(() => connected);
                serviceMock
                    .Setup(s => s.Stop(It.IsAny<CancellationToken>()))
                    .Callback(() => connected = false)
                    .Returns(Task.CompletedTask);

                var itemHandler = handleItem ? CreateTestCategoryItemHandler(serviceProvider) : null;
                var item = handleItem ? CreateTestCategoryItem() : null;

                serviceMock
                    .Setup(s => s.Start(It.IsAny<CancellationToken>()))
                    .Returns(async (CancellationToken cancellationToken) =>
                    {
                        connected = true;
                        serviceMock.Raise(s => s.ConnectedAsync += null,
                            serviceMock.Object,
                            new ConnectedAsyncEventArgs(true, null, cancellationToken));

                        if (itemHandler != null && item != null)
                        {
                            await Task.Delay(categoryItemDelay, cancellationToken);
                            await itemHandler.HandleItem(item, cancellationToken);
                        }
                    });

                return serviceMock.Object;
            });

        return factoryMock.Object;
    }

    private static TestCategoryQueueItemHandler CreateTestCategoryItemHandler(IServiceProvider serviceProvider)
    {
        var messageSender = serviceProvider.GetRequiredKeyedService<IMessageSender>("importqueue");
        var taskQueue = serviceProvider.GetRequiredKeyedService<IBackgroundTaskQueue>("ImportBackgroundTaskQueue");
        return new TestCategoryQueueItemHandler(taskQueue, messageSender, "category");
    }

    private static IImportCategory<CategoryItem> CreateTestCategoryItem()
    {
        var itemMock = new Mock<IImportCategory<CategoryItem>>();
        itemMock.SetupGet(i => i.Category).Returns(new CategoryItem
        {
            ItemId = 1,
            Name = "Test category",
            Url = "http://test.local/category/1"
        });
        itemMock.SetupGet(i => i.CategorySourceUrl).Returns("http://test.local/categories");
        itemMock.SetupGet(i => i.SourceName).Returns("test-shop");
        itemMock.SetupGet(i => i.SourceUrl).Returns("http://test.local");
        return itemMock.Object;
    }

    // Заглушки с именами, совпадающими с ImplementationTypeName из настроек
    // (ImportSettings/shopProducts.json и shopCategories.json). GetServiceType()
    // в моке фабрики сопоставляется по простому имени типа.
    private sealed class ShopProductsJsonStatefulService { }
    private sealed class ShopProductsJsonPagingStatefulService { }
    private sealed class CategoryService { }
}