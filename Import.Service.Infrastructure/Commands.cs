using Db.Infrastructure;
using Import.Settings.Interfaces;

namespace Import.Service.Infrastructure;

public record AddImportServiceCommand(string Name, IImportSettings ImportSettings, IImportIdentificableSource Source) : ICommand;

public record StopServiceCommand(Guid Guid) : ICommand;

public record StartServiceCommand(Guid Guid) : ICommand;

public record StopAllServicesCommand : ICommand;

public record AddImportServiceFromSettingsCommand(IImportSettings ShopSettings, IImportSource? Source = null) : ICommand;

public record QueueSourceItemToServiceCommand(string Name, IImportIdentificableSource SourceItem,
IImportSettings ImportSettings) : ICommand;