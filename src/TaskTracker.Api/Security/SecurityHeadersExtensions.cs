namespace TaskTracker.Api.Security;

public static class SecurityHeadersExtensions
{
    // The API only returns data, so browsers are told not to guess content types, not to run
    // or load anything from a response, not to show it in a frame and not to send a referrer.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
            return next(context);
        });
}
