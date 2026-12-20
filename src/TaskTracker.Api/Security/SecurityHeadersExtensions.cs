namespace TaskTracker.Api.Security;

public static class SecurityHeadersExtensions
{
    // API responses are data only, so nothing may be run or loaded from them.
    private const string ApiPolicy = "default-src 'none'; frame-ancestors 'none'";

    // The web console may load its own files and call its own origin, nothing else.
    private const string ConsolePolicy =
        "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    // Browsers are also told not to guess content types and not to send a referrer.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.ContentSecurityPolicy =
                    context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true
                        ? ConsolePolicy
                        : ApiPolicy;
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
            return next(context);
        });
}
