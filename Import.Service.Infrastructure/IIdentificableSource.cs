using Import.Settings.Interfaces;

namespace Import.Service.Infrastructure;

public interface IIdentificableSource
{
    int Id { get; }
}

public interface IImportIdentificableSource : IImportSource, IIdentificableSource { }