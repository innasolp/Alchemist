using ShopImport.Test.Log;

namespace ShopImport.Test.Server.Fixtures;

public interface ILoggedContext
{
    FixtureLogContext FixtureLoggingContext { get; }
}
