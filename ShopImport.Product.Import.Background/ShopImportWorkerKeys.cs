namespace ShopImport.Product.Import.Background;

public static class ShopImportWorkerKeys
{
    public const string EventMessageReceiverKey = "EventMessageReceiver";

    public const string AckEventMessageReceiverKey = "AckEventMessageReceiver";

    public const string EventMessageSenderKey = "EventMessageSender";

    public const string InitImportSettings = "InitImportSettings";

    public const string ProcessedImportSettings = "ProcessedImportSettings";
}
