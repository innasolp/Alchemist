using ShopImport.Test.Log;
using ShopImport.Test.SettingsAPIFactory;
using ShopImport.Test.SignalRWebAppFactory;
using Microsoft.AspNetCore.TestHost;

namespace ShopImport.Test.ImportSettingsWebApp.Factory;

public class ImportsettingsWebAppFullFactory(bool isApi, string? shopApiHost, int httpPort, int httpsPort,
    string settingsApiDbConnectionString, int settingsApiHttpPort, int settingsApiHttpsPort,
   TestServer signalRTestServer
        ) : ImportSettingsWebAppFactory(isApi, shopApiHost, httpPort, httpsPort,
        SettingsApiHelper.CreateSettingsApiHttpClient(settingsApiDbConnectionString, settingsApiHttpPort, settingsApiHttpsPort, signalRTestServer))
{ 
    public ImportsettingsWebAppFullFactory(bool isApi, string? shopApiHost, int httpPort, int httpsPort,       
       string settingsApiConnectionDbSection, int settingsApiHttpPort, int settingsApiHttpsPort)
        : this(isApi, shopApiHost, httpPort, httpsPort, 
              settingsApiConnectionDbSection, settingsApiHttpPort, settingsApiHttpsPort,
              new SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext>().Server)
    {
    }
}