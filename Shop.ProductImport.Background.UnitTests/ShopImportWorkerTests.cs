using ShopImport.Import.Settings;
using ShopImport.Product.Import.Background;
using ShopImport.Product.Import.Background.Settings;
using Db.Infrastructure;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;
using Message.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using Shop.Interfaces;
using Xunit.Abstractions;

namespace Shop.ProductImport.Background.UnitTests;

public class ShopImportWorkerTests
{
    private readonly ITestOutputHelper _output;

    private record ErrorLogMessage(string Message, Exception? Exception);

    private readonly Mock<ICommandHandler<StartServiceCommand>> _startServiceCommandHandlerMock = new();

    private readonly Mock<ICommandHandler<StopServiceCommand>> _stopServiceCommandHandlerMock = new();

    private readonly Mock<ICommandHandler<QueueSourceItemToServiceCommand, (Guid ParentGuid, Guid ServiceGuid)>> _queueShopCategoryToServicesCommandHandlerMock = new();

    private readonly Mock<ICommandHandler<StopAllServicesCommand>> _stopAllServicesCommandHandlerMock = new();

    private readonly Mock<ICommandHandler<AddImportServiceCommand, Guid>> _addImportServiceCommandHandlerMock = new();

    private readonly Mock<ILogger<ShopImportWorker>> _loggerMock = new();

    private readonly List<ErrorLogMessage> _errorLogMessages = [];

    private readonly Mock<IMessageReceiver> _eventMessageReceiverMock = new();

    private readonly Mock<IAcknowlegefulMessageReceiver> _ackReceiverMock = new();

    private readonly Mock<IMessageSender> _senderMock = new();

    private readonly Mock<ISettingsAdapter> _settingsAdapterMock = new();

    private readonly Mock<IShopDataService> _shopDataServiceMock = new();

    private readonly Mock<IImportSettingsProvider> _importSettingsProviderMock = new();

    public ShopImportWorkerTests(ITestOutputHelper output)
    {
        _output = output;

        _settingsAdapterMock
            .Setup(a => a.GetAllShopImportSettings(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, IImportSettings>());

        _loggerMock.Setup(l => l.Log(It.Is<LogLevel>(logLevel => logLevel == LogLevel.Error),
        It.IsAny<EventId>(),
        It.IsAny<It.IsAnyType>(),
        It.IsAny<Exception?>(),
        It.IsAny<Func<It.IsAnyType, Exception?, string?>>())
        ).Callback(new InvocationAction(invocation =>
        {
            _errorLogMessages.Add(new ErrorLogMessage(invocation.Arguments[2].ToString(),
             invocation.Arguments[3] as Exception));
        }));
    }

    private ShopImportWorker CreateShopImportWorker()
    {
        return new ShopImportWorker(
            _loggerMock.Object,
            _shopDataServiceMock.Object,
            _importSettingsProviderMock.Object,
            _eventMessageReceiverMock.Object,
            _ackReceiverMock.Object,
            _senderMock.Object,
            [_settingsAdapterMock.Object],
            _startServiceCommandHandlerMock.Object,
            _stopServiceCommandHandlerMock.Object,
            _queueShopCategoryToServicesCommandHandlerMock.Object,
            _stopAllServicesCommandHandlerMock.Object,
            _addImportServiceCommandHandlerMock.Object
        );
    }

    private void OutputError(ErrorLogMessage errorLogMessage)
    {
        _output.WriteLine(errorLogMessage.Message);
        if (errorLogMessage.Exception != null)
        {
            _output.WriteLine(errorLogMessage.Exception.Message);
            _output.WriteLine(errorLogMessage.Exception.StackTrace);
        }
        _output.WriteLine(string.Empty);
    }

    [Fact]
    public async Task ExecuteAsync_StartsReceiver_RegistersServiceStartHandler_And_LogsConnection()
    {
        // Arrange
        Func<Guid, Task>? startHandler = null;
        _eventMessageReceiverMock
            .Setup(r => r.On<Guid>(It.IsAny<string>(), It.IsAny<Func<Guid, Task>>()))
            .Callback<string, Func<Guid, Task>>((_, h) =>
            {
                startHandler = h;
            });

        _eventMessageReceiverMock
            .Setup(r => r.Start(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _ackReceiverMock
            .Setup(r => r.Start(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var worker = CreateShopImportWorker();

        try
        {
            // Act
            await worker.StartAsync(CancellationToken.None);

            // Wait for ExecuteAsync to complete its initialization
            if (worker.ExecuteTask != null)
                await worker.ExecuteTask;

            // Assert
            _eventMessageReceiverMock.Verify(r => r.Start(It.IsAny<CancellationToken>()), Times.Once);
            _eventMessageReceiverMock.Verify(r => r.On<Guid>(
                ShopImport.Messages.Common.Messages.ServiceStart,
                It.IsAny<Func<Guid, Task>>()));

            // logger should have been called with "Import service connected to messaging host."
            _loggerMock.Verify(l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Import service connected to messaging host")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);

            // startHandler must be captured
            Assert.NotNull(startHandler);
        }
        catch
        {
            foreach (var error in _errorLogMessages)
                OutputError(error);

            throw;
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithSettings_CreatesService_And_StartsIt()
    {
        // Arrange
        var serviceGuid = Guid.NewGuid();
        var startServiceName = "Service_" + serviceGuid.ToString();
        var shopUrl = "http://test.local";

        var shopImportSettings = new ProductShopImportSettings
        {
            ShopName = startServiceName,
            ShopUrl = shopUrl,
            ProductUrlFormat = "http://test.local/api/products",
            IsAggregate = false
        };

        _settingsAdapterMock
            .Setup(a => a.GetAllShopImportSettings(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, IImportSettings> { { startServiceName, shopImportSettings } });

        _importSettingsProviderMock
            .Setup(p => p.TryGet<ProductShopImportSettings>(
                It.IsAny<IImportSettings>(),
                out It.Ref<ProductShopImportSettings>.IsAny,
                out It.Ref<Exception>.IsAny))
          .Callback((IImportSettings settings, out ProductShopImportSettings outVal, out Exception? outException) =>
        {
            outVal = shopImportSettings;
            outException = null;
        }).Returns(true);

        _importSettingsProviderMock
            .Setup(p => p.TryGet<bool>(It.IsAny<IImportSettings>(), "IsAggregate", out It.Ref<bool>.IsAny))
            .Returns((IImportSettings settings, string key, out bool value) =>
            {
                value = false;
                return true;
            });

        var shopMock = new Mock<IShop>();
        shopMock.Setup(s => s.Id).Returns(1);
        shopMock.Setup(s => s.Name).Returns(startServiceName);
        shopMock.Setup(s => s.Url).Returns(shopUrl);

        _shopDataServiceMock
            .Setup(d => d.GetShop(shopMock.Object.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IShop?)null);

        _shopDataServiceMock
            .Setup(d => d.GetShopByName(startServiceName, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IShop?)null);

        _shopDataServiceMock
            .Setup(d => d.GetShopByUrl(shopUrl, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IShop?)null);

        _shopDataServiceMock
            .Setup(d => d.CreateShop(It.IsAny<IShop>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(shopMock.Object);

        _addImportServiceCommandHandlerMock
            .Setup(r => r.Handle(It.IsAny<AddImportServiceCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceGuid);

        _startServiceCommandHandlerMock
            .Setup(r => r.Handle(It.IsAny<StartServiceCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _eventMessageReceiverMock
            .Setup(r => r.Start(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _ackReceiverMock
            .Setup(r => r.Start(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var worker = CreateShopImportWorker();

        try
        {
            // Act
            await worker.StartAsync(CancellationToken.None);

            if (worker.ExecuteTask != null)
                await worker.ExecuteTask;

            // Assert - CreateShop should be called during model creation
            _shopDataServiceMock.Verify(d => d.CreateShop(
                It.Is<IShop>(s => s.Name == startServiceName && s.Url == "http://test.local"),
                It.IsAny<CancellationToken>()), Times.Once);

            // Assert - AddImportServiceCommandHandler should be called with correct name
            _addImportServiceCommandHandlerMock.Verify(m => m.Handle(
                It.Is<AddImportServiceCommand>(c => c.Name == startServiceName),
                It.IsAny<CancellationToken>()), Times.Once);

            // Assert - StartServiceCommandHandler should be called with the returned guid
            _startServiceCommandHandlerMock.Verify(m => m.Handle(
                It.Is<StartServiceCommand>(c => c.Guid == serviceGuid),
                It.IsAny<CancellationToken>()), Times.Once);

            // Verify logger logged starting message
            _loggerMock.Verify(l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Starting service with guid")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce);
        }
        catch
        {
            foreach (var error in _errorLogMessages)
                OutputError(error);
            throw;
        }
    }

    [Fact]
    public async Task StopAsync_StopsReceiverAndSender_And_RequestsStopAllServices()
    {
        // Arrange
        _eventMessageReceiverMock
            .Setup(r => r.Stop(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _senderMock
            .Setup(s => s.Stop(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var worker = CreateShopImportWorker();

        try
        {
            // Act
            await worker.StopAsync(CancellationToken.None);

            // Assert
            _stopAllServicesCommandHandlerMock.Verify(m => m.Handle(It.IsAny<StopAllServicesCommand>(), It.IsAny<CancellationToken>()), Times.Once);
            _eventMessageReceiverMock.Verify(r => r.Stop(It.IsAny<CancellationToken>()), Times.Once);
            _senderMock.Verify(s => s.Stop(It.IsAny<CancellationToken>()), Times.Once);

            // No warnings expected in the normal path
            _loggerMock.Verify(l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never);
        }
        catch
        {
            foreach (var error in _errorLogMessages)
                OutputError(error);
            throw;
        }
    }

    [Fact]
    public async Task StopAsync_WhenReceiverThrows_LogsWarning_And_StillAttemptsToStopSender()
    {
        // Arrange
        _eventMessageReceiverMock
            .Setup(r => r.Stop(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("receiver failure"));

        _senderMock
            .Setup(s => s.Stop(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var worker = CreateShopImportWorker();

        try
        {
            // Act
            await worker.StopAsync(CancellationToken.None);

            // Assert mediator called and sender still stopped
            _stopAllServicesCommandHandlerMock.Verify(m => m.Handle(It.IsAny<StopAllServicesCommand>(), It.IsAny<CancellationToken>()), Times.Once);
            _senderMock.Verify(s => s.Stop(It.IsAny<CancellationToken>()), Times.Once);

            // Logger should have at least one warning for the receiver stop failure
            _loggerMock.Verify(l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error stopping event message receiver") || v.ToString().Contains("Error while requesting all services to stop")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce);
        }
        catch
        {
            foreach (var error in _errorLogMessages)
                OutputError(error);
            throw;
        }
    }
}