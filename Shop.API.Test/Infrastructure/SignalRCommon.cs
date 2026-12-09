using ShopImport.Test.Log;
using ShopImport.Test.SignalRWebAppFactory;
using Message.Interfaces;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Shop.API.Test.Infrastructure;

internal static class SignalRCommon
{
    /// <summary>
    /// Заменяет SignalR-отправители на моки, чтобы тесты, не проверяющие SignalR,
    /// не пытались подключиться к реальному хабу.
    /// <para>
    /// API регистрирует отправителей как keyed-сервисы (ключ — настроенный url),
    /// поэтому недостаточно заменить только не-keyed <see cref="IMessageSender"/>:
    /// keyed-обработчики (<c>AddKeyedBackgroundMessageHandlers</c>) разрешают
    /// <c>IMessageSender</c> по ключу, и при отсутствии keyed-регистрации сохранение
    /// изменений падает с <c>ComponentNotRegisteredException</c>. Поэтому все
    /// keyed/не-keyed регистрации удаляются, а мок регистрируется как под теми же
    /// ключами, так и без ключа.
    /// </para>
    /// </summary>
    public static void ConfigureSignalRMock(this IServiceCollection services)
    {
        var senderDescriptors = services.Where(s => s.ServiceType == typeof(IMessageSender)).ToList();
        senderDescriptors.ForEach(descriptor => services.Remove(descriptor));

        var ackSenderDescriptors = services.Where(s => s.ServiceType == typeof(IAcknowlegefulMessageSender)).ToList();
        ackSenderDescriptors.ForEach(descriptor => services.Remove(descriptor));

        var messageSenderMock = new Mock<IMessageSender>();
        messageSenderMock.Setup(s => s.Start(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        messageSenderMock.Setup(s => s.Send(It.IsAny<It.IsAnyType>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        services.AddSingleton(messageSenderMock.Object);

        foreach (var descriptor in senderDescriptors.Where(descriptor => descriptor.IsKeyedService))
            services.AddKeyedSingleton(typeof(IMessageSender), descriptor.ServiceKey, messageSenderMock.Object);

        var ackMessageSenderMock = new Mock<IAcknowlegefulMessageSender>();
        ackMessageSenderMock.Setup(s => s.Start(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        ackMessageSenderMock.Setup(s => s.Send(It.IsAny<It.IsAnyType>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        ackMessageSenderMock.Setup(s => s.Send(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<It.IsAnyType>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        services.AddSingleton(ackMessageSenderMock.Object);

        foreach (var descriptor in ackSenderDescriptors.Where(descriptor => descriptor.IsKeyedService))
            services.AddKeyedSingleton(typeof(IAcknowlegefulMessageSender), descriptor.ServiceKey, ackMessageSenderMock.Object);
    }

    private static SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext> _signalRWebAppFactory;

    public static SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext> SignalRWebAppFactory
    {
        get
        {
            _signalRWebAppFactory ??= new SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext>();
            return _signalRWebAppFactory;
        }
    }
}