namespace TaskTracker.Api.Webhooks;

public static class WebhookExtensions
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddWebhooks(this IServiceCollection services)
    {
        services.AddHttpClient(WebhookSender.ClientName, client => client.Timeout = Timeout)
            .ConfigurePrimaryHttpMessageHandler(PublicNetwork.CreateHandler)
            // The default request logging would write receiver URLs, which often contain tokens.
            .RemoveAllLoggers();
        services.AddSingleton<WebhookQueue>();
        services.AddSingleton<WebhookSender>();
        services.AddHostedService<WebhookDispatcher>();
        return services;
    }
}
