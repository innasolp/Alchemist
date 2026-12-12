using System.Collections.Concurrent;
using ShopImport.Import.Settings;
using ShopImport.Product.Entities;
using ShopImport.Product.Import.Background.Models;
using ShopImport.Product.Import.Background.Settings;
using Db.Infrastructure;
using Import.Catalog.Product.Interfaces;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;
using Message.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Interfaces;
using ShopSettings.Interfaces;

namespace ShopImport.Product.Import.Background;

public class ShopImportWorker : BackgroundService
{
    private readonly ILogger<ShopImportWorker> _logger;
    private readonly IMessageReceiver _eventMessageReceiver;
    private readonly IAcknowlegefulMessageReceiver _ackEventMessageReceiver;
    private readonly IMessageSender _eventMessageSender;
    private readonly IEnumerable<ISettingsAdapter> _initSettingsAdapters;
    private readonly ICommandHandler<StartServiceCommand> _startServiceCommandHandler;
    private readonly ICommandHandler<StopServiceCommand> _stopServiceCommandHandler;
    private readonly ICommandHandler<QueueSourceItemToServiceCommand, (Guid ParentGuid, Guid ServiceGuid)> _queueShopCategoryToServicesCommandHandler;
    private readonly ICommandHandler<AddImportServiceCommand, Guid> _addImportServiceCommandHandler;
    private readonly ICommandHandler<StopAllServicesCommand> _stopAllServicesCommandHandler;

    private readonly SemaphoreSlim _shopCategorySemaphore = new(1, 1);

    private readonly SemaphoreSlim _shopSemaphore = new(1, 1);

    private BlockingCollection<IShopModel> ShopModels { get; } = [];

    private readonly ConcurrentDictionary<string, IImportSettings> _importSettingsDictionary = [];

    private readonly ConcurrentDictionary<string, (int ShopId, ShopSettingType ShopSettingType)> _shopImportSettingsDictionary = [];

    private readonly List<ShopCategory> _pendingShopCategories = [];

    private readonly Lock _shopModelsLock = new();

    private readonly IShopDataService _shopDataService;
    private readonly IImportSettingsProvider _importSettingsProvider;

    public ShopImportWorker(ILogger<ShopImportWorker> logger,
        IShopDataService shopDataService,
        IImportSettingsProvider importSettingsProvider,
        [FromKeyedServices(ShopImportWorkerKeys.EventMessageReceiverKey)] IMessageReceiver eventMessageReceiver,
        [FromKeyedServices(ShopImportWorkerKeys.AckEventMessageReceiverKey)] IAcknowlegefulMessageReceiver ackEventMessageReceiver,
        [FromKeyedServices(ShopImportWorkerKeys.EventMessageSenderKey)] IMessageSender eventMessageSender,
        [FromKeyedServices(ShopImportWorkerKeys.InitImportSettings)] IEnumerable<ISettingsAdapter> settingsAdapters,
        ICommandHandler<StartServiceCommand> startServiceCommandHandler,
        ICommandHandler<StopServiceCommand> stopServiceCommandHandler,
        ICommandHandler<QueueSourceItemToServiceCommand, (Guid ParentGuid, Guid ServiceGuid)> queueShopCategoryToServicesCommandHandler,
        ICommandHandler<StopAllServicesCommand> stopAllServicesCommandHandler,
        ICommandHandler<AddImportServiceCommand, Guid> addImportServiceCommandHandler)
    {
        _logger = logger;
        _shopDataService = shopDataService;
        _importSettingsProvider = importSettingsProvider;
        _eventMessageReceiver = eventMessageReceiver;
        _ackEventMessageReceiver = ackEventMessageReceiver;
        _eventMessageSender = eventMessageSender;
        _initSettingsAdapters = settingsAdapters;

        _eventMessageReceiver.On<ShopCategory>(Messages.Common.Messages.CategoryAdded, OnShopCategoryAdded);

        _eventMessageReceiver.On<ServiceMessage>(Messages.Common.Messages.ServiceStarting, OnServiceStarting);
        _eventMessageReceiver.On<ServiceStartedMessage>(Messages.Common.Messages.ServiceStarted, OnServiceStarted);
        _eventMessageReceiver.On<Guid>(Messages.Common.Messages.ServiceStop, OnStopServiceAsync);
        _eventMessageReceiver.On<ServiceMessage>(Messages.Common.Messages.ServiceStopped, OnServiceStoppedAsync);

        _startServiceCommandHandler = startServiceCommandHandler;
        _stopServiceCommandHandler = stopServiceCommandHandler;
        _queueShopCategoryToServicesCommandHandler = queueShopCategoryToServicesCommandHandler;
        _stopAllServicesCommandHandler = stopAllServicesCommandHandler;
        _addImportServiceCommandHandler = addImportServiceCommandHandler;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!_ackEventMessageReceiver.IsConnected)
                await _ackEventMessageReceiver.Start(cancellationToken);

            if (_ackEventMessageReceiver.IsConnected)            
            {   
                await _ackEventMessageReceiver.On<Settings.ShopSettings>(Messages.Common.Messages.ShopSettingsCreated, OnShopSettingsCreatedAsync, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect import service to ack events messaging host: {Message}", ex.Message);
        }

        await base.StartAsync(cancellationToken);
    }

    private Task OnServiceStarted(ServiceStartedMessage serviceStartedMessage)
    {
        if (serviceStartedMessage.Success)
            _logger.LogInformation("Service {Name} {Guid} started successfully.", serviceStartedMessage.Name, serviceStartedMessage.Guid);
        else
            _logger.LogWarning("Service {Name} {Guid} failed on start.", serviceStartedMessage.Name, serviceStartedMessage.Guid);

        return Task.CompletedTask;
    }

    private Task OnServiceStarting(ServiceMessage serviceMessage)
    {
        _logger.LogInformation("Service {Name} {Guid} starting.", serviceMessage.Name, serviceMessage.Guid);
        return Task.CompletedTask;
    }

    private Task OnServiceStoppedAsync(ServiceMessage serviceMessage)
    {
        _logger.LogInformation("Service {Name} {Guid} stopped.", serviceMessage.Name, serviceMessage.Guid);
        return Task.CompletedTask;
    }

    private async Task OnStopServiceAsync(Guid guid)
    {
        _logger.LogInformation("Stopping service {Guid} started.", guid);

        try
        {
            await _stopServiceCommandHandler.Handle(new StopServiceCommand(guid));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Service {Guid} stopping error.", guid);
        }
    }

    private async Task StartServiceAsync(Guid guid, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting service with guid {Guid}.", guid);

        try
        {
            await _startServiceCommandHandler.Handle(new StartServiceCommand(guid), stoppingToken);
            _logger.LogInformation("Service {Guid} started.", guid);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Service {Guid} starting failed.", guid);
        }
    }

    private async Task OnShopCategoryAdded(ShopCategory shopCategory)
    {
        if (string.IsNullOrEmpty(shopCategory.Url) || shopCategory.IsParent) return;

        var entered = false;
        try
        {
            entered = await _shopCategorySemaphore.WaitAsync(TimeSpan.FromSeconds(30));
            if (!entered)
            {
                _logger.LogWarning("Timeout waiting for shop category semaphore for url {Url}. Skipping.", shopCategory.Url);
                return;
            }

            IProductShopModel? shop;
            lock (_shopModelsLock)
            {
                shop = ShopModels.OfType<IProductShopModel>().FirstOrDefault(s => s.Id == shopCategory.ShopId);
                if (shop == null)
                {
                    _pendingShopCategories.Add(shopCategory);
                    return;
                }
            }

            if (shop.RootCategories.Count > 0 && !await CheckForRootCategoryInAncestor(shopCategory.Id, 
                  shop.RootCategories.OfType<IProductCatalogCategory>()))
            {
                EnqueuePendingShopCategory(shopCategory);
                return;
            }
            
            //todo when????
            var shopImportSettingsItem = _shopImportSettingsDictionary.FirstOrDefault(s => s.Value.ShopId == shop.Id
                    && s.Value.ShopSettingType == ShopSettingType.Product);
            if(shopImportSettingsItem.Value == default)
            {
                EnqueuePendingShopCategory(shopCategory);
                return;
            }

            var productShopCategory = shopCategory.ToProductShopCategoryModel();
            var sourceItem = shop.AddSourceItem(productShopCategory);
            var serviceName = $"{shopImportSettingsItem.Key}_{shopCategory.Url}";
            
            await _queueShopCategoryToServicesCommandHandler.Handle(
                new QueueSourceItemToServiceCommand(serviceName, sourceItem, _importSettingsDictionary[shopImportSettingsItem.Key]));

            _logger.LogInformation("Service {serviceName} for shop category {Url} started.", serviceName, shopCategory.Url);    
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while queueing shop category {Url}.", shopCategory.Url);
        }
        finally
        {
            if (entered)
                _shopCategorySemaphore.Release();
        }
    }

    private async Task<bool> CheckForRootCategoryInAncestor(int id, IEnumerable<IProductCatalogCategory> rootCategories, CancellationToken cancellationToken = default)
    {
        var hasAncestorInRootCategories = false;

        foreach (var rootCategory in rootCategories)
        {
            if ((await _shopDataService.CheckCategoryForItemAncestor(id, rootCategory.ItemId, cancellationToken)) == true)
            {
                hasAncestorInRootCategories = true;
                break;
            }
        }

        return hasAncestorInRootCategories;
    }

    private async Task OnShopSettingsCreatedAsync(string msgId, Settings.ShopSettings newShopSettings)
    {
        if (newShopSettings.Type == ShopSettingType.Service)
        {
            _logger.LogWarning($"Settings type of id={newShopSettings.Id} is Service.");
            return;
        }

        _logger.LogInformation("Handling of settings {Name} for shop id={ShopId} started.", newShopSettings.Name, newShopSettings.ShopId);

        try
        {
            IShopImportSettings? shopImportSettings = (newShopSettings.Type == ShopSettingType.Product
             ? (IShopImportSettings?)newShopSettings.ToShopImportSettings<ProductShopImportSettings>()
             : newShopSettings.ToShopImportSettings<CategoryShopImportSettings>())
             ?? throw new InvalidOperationException($"{nameof(newShopSettings)} cannot be converted to a valid Import Setting");

            var shopModel = await _shopDataService.GetShopModelAsync(shopImportSettings);

            var guid = await _addImportServiceCommandHandler.Handle(
                new AddImportServiceCommand(shopImportSettings.Name, shopImportSettings, shopModel));

            _logger.LogInformation("New service {Name} with id {Guid} added", newShopSettings.Name, guid);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Service creation for shop settings {Name} failed.", newShopSettings.Name);
        }
    }

    private async Task AddShopModelAsync(IShopModel shopModel, CancellationToken cancellationToken = default)
    {
        IShopModel target;
        List<ShopCategory> pendingCategories;

        lock (_shopModelsLock)
        {
            var existing = ShopModels.FirstOrDefault(s => s.Name == shopModel.Name && s.Type == shopModel.Type);
            target = existing ?? shopModel;

            if (existing == null)
                ShopModels.Add(shopModel, cancellationToken);

            pendingCategories = [.. _pendingShopCategories.Where(x => x.ShopId == target.Id)];
            pendingCategories.ForEach(x => _pendingShopCategories.Remove(x));
        }

        // Ожидавшие категории из событий добавляются в Categories (а не в RootCategories),
        // и только если они являются потомками категорий из RootCategories.
        if (target is IProductShopModel productShopModel)
        {
            foreach (var pendingCategory in pendingCategories)
                await AddShopCategoryToProductModelAsync(productShopModel, pendingCategory, cancellationToken);
        }
    }

    private async Task AddShopCategoryToProductModelAsync(IProductShopModel productShopModel,
        ShopCategory shopCategory, CancellationToken cancellationToken = default)
    {
        // 4) Категория попадает в Categories только если она является потомком одной из категорий
        //    RootCategories. Если RootCategories пустой — добавляем без проверки.
        if (productShopModel.RootCategories.Count > 0
            && !await CheckForRootCategoryInAncestor(shopCategory.Id,
                productShopModel.RootCategories.OfType<IProductCatalogCategory>(), cancellationToken))
        {
            return;
        }

        if (productShopModel.Categories.OfType<IProductCatalogCategory>().All(c => c.ItemId != shopCategory.ItemId))
            productShopModel.AddSourceItem(shopCategory.ToProductShopCategoryModel());
    }

    private void EnqueuePendingShopCategory(ShopCategory shopCategory)
    {
        lock (_shopModelsLock)
            _pendingShopCategories.Add(shopCategory);
    }

    private async Task StartNewService(string name, IImportSettings importSettings, CancellationToken cancellationToken)
    {
        Guid serviceGuid;

        await _shopSemaphore.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);

        try
        {
            var shopImportSettings = importSettings.ToShopImportSettings(_importSettingsProvider);

            var shopModel = await _shopDataService.GetShopModelAsync(shopImportSettings, cancellationToken)
               ?? await _shopDataService.CreateShopModelAsync(shopImportSettings, cancellationToken);

            await AddShopModelAsync(shopModel, cancellationToken);

            _shopImportSettingsDictionary.TryAdd(name, (shopModel.Id, shopImportSettings.Type));

            serviceGuid = await _addImportServiceCommandHandler.Handle(
                new AddImportServiceCommand(name, importSettings, shopModel),
                 cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogInformation("Service {Name} couldn't be created. See details in error log.", name);
            _logger.LogError(e, "Couldn't create the service {Name}.", name);
            return;
        }
        finally
        {
            _shopSemaphore.Release();
        }

        _logger.LogInformation("Service {Name}  {Guid} is initialized.", name, serviceGuid);

        try
        {
            _logger.LogInformation("Starting service with guid {Guid}.", serviceGuid);
            await _startServiceCommandHandler.Handle(new StartServiceCommand(serviceGuid), cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogInformation("Service {Name} {serviceGuid} couldn't be started. See details in error log.", name, serviceGuid);
            _logger.LogError(e, "Couldn't start the service {Name} {serviceGuid}.", name, serviceGuid);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await StartEventMessageReceiverAsync(stoppingToken);

        try
        {
            var allShopImportSettings = await GetAllImportSettingsAsync(stoppingToken);
            foreach (var item in allShopImportSettings)
                _importSettingsDictionary.TryAdd(item.Key, item.Value);

            await Parallel.ForEachAsync(_importSettingsDictionary, stoppingToken, async (kvp, token) =>
            {
                await StartNewService(kvp.Key, kvp.Value, token);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during startup: {Message}", ex.Message);
        }
    }

    private async Task StartEventMessageReceiverAsync(CancellationToken stoppingToken)
    {
        try
        {
            async Task startServiceAsync(Guid guid) => await StartServiceAsync(guid, stoppingToken);

            await _eventMessageReceiver.Start(stoppingToken);

            _eventMessageReceiver.On<Guid>(Messages.Common.Messages.ServiceStart, startServiceAsync);

            _logger.LogInformation("Import service connected to messaging host.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect import service to messaging host: {Message}", ex.Message);
        }
    }

    private async Task<Dictionary<string, IImportSettings>> GetAllImportSettingsAsync(CancellationToken cancellationToken = default)
    {
        var allShopImportSettings = new Dictionary<string, IImportSettings>(StringComparer.OrdinalIgnoreCase);
        foreach (var adapter in _initSettingsAdapters)
        {
            var shopImportSettings = await adapter.GetAllShopImportSettings(cancellationToken);
            foreach (var kv in shopImportSettings)
            {
                if (!allShopImportSettings.ContainsKey(kv.Key))
                    allShopImportSettings.Add(kv.Key, kv.Value);
            }
        }

        return allShopImportSettings;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _stopAllServicesCommandHandler.Handle(new StopAllServicesCommand(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while requesting all services to stop: {Message}", ex.Message);
        }

        try
        {
            await _eventMessageReceiver.Stop(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error stopping event message receiver: {Message}", ex.Message);
        }

        try
        {
            await _eventMessageSender.Stop(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error stopping event message sender: {Message}", ex.Message);
        }

        try
        {
            await _ackEventMessageReceiver.Stop(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error stopping ack event message receiver: {Message}", ex.Message);
        }

        try
        {
            _shopSemaphore.Dispose();
            _shopCategorySemaphore.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Error disposing semaphore: {Message}", ex.Message);
        }

        await base.StopAsync(cancellationToken);
    }
}