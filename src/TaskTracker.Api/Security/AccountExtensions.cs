using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Security;

public static class AccountExtensions
{
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddScoped<CurrentUser>();
        services.AddSingleton<TokenIssuer>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.MapInboundClaims = false);
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>>(provider =>
            new ConfigureNamedOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.TokenValidationParameters = provider.GetRequiredService<TokenIssuer>().ValidationParameters));
        return services;
    }

    // Fills CurrentUser from the validated token. A bearer token that is not valid is refused
    // instead of ignored: otherwise a task meant to be private would be created as public
    // once the token expires.
    public static IApplicationBuilder UseCurrentUser(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var current = context.RequestServices.GetRequiredService<CurrentUser>();
            current.Id = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            current.DisplayName = context.User.Identity.Name;
        }
        else if (context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            // Signing in again must work even while an old token is still being sent.
            && !context.Request.Path.StartsWithSegments("/api/v1/auth/login")
            && !context.Request.Path.StartsWithSegments("/api/v1/auth/register"))
        {
            context.Response.Headers.WWWAuthenticate = "Bearer error=\"invalid_token\"";
            await Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid token",
                detail: "The access token is not valid or has expired. Sign in again.")
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    });
}
