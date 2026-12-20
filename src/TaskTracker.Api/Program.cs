using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TaskTracker.Api;
using TaskTracker.Api.Data;
using TaskTracker.Api.Endpoints;
using TaskTracker.Api.Observability;
using TaskTracker.Api.Security;
using TaskTracker.Api.Services;
using TaskTracker.Api.Webhooks;

var builder = WebApplication.CreateBuilder(args);

// Do not advertise the server software.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// The OpenAPI document reports the same version as GET /version.
// ASP.NET adds the address the app was started on (for example http://localhost:5000),
// which is wrong once the document is published. With no "servers" entry, OpenAPI
// clients use the address the document was loaded from.
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Version = AppVersion.Current;
        document.Servers?.Clear();
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Optional. Signed-in users also see and create their private tasks."
        };
        return Task.CompletedTask;
    }));

// Enum values are written as words ("Todo") instead of numbers (0) in JSON,
// and numbers are rejected as input.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

// The connection string comes from configuration (appsettings.json or the
// ConnectionStrings__Default environment variable), so nothing is hardcoded here.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

// Correlation ids, metrics and health checks.
builder.Services.AddObservability();
builder.Services.AddClientRateLimiting(builder.Configuration);
builder.Services.AddAccounts();
builder.Services.AddWebhooks();

// Error responses (404, malformed JSON, unknown status filter, unexpected failures) get a
// problem details JSON body instead of an empty one. The correlation id in it leads to the logs.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["correlationId"] =
        context.HttpContext.RequestServices.GetRequiredService<CorrelationContext>().Id);

// Scoped: one DbContext and one store per HTTP request.
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<ITaskStore, EfTaskStore>();

var app = builder.Build();

// Fails here, not on the first sign-in, if the signing key is too short.
app.Services.GetRequiredService<TokenIssuer>();

// Create or update the database schema at startup by applying pending migrations.
try
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}
catch (SqliteException ex)
{
    // The most common cause is a folder that does not exist or is not writable by the
    // container user (for example a bind-mounted /data). Say so instead of printing a stack trace.
    var path = new SqliteConnectionStringBuilder(connectionString).DataSource;
    app.Logger.LogCritical(
        "Cannot open or update the database '{Path}' ({Message}). Check that its folder exists and is writable by the user running the app.",
        path, ex.Message);
    return 1;
}

// First, so that every response has the headers and every request is logged.
app.UseMiddleware<CorrelationMiddleware>();
app.UseSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    // Unhandled exceptions become a generic 500 problem details body; no stack trace leaks.
    app.UseExceptionHandler();
}

app.UseStatusCodePages();

// The web console. Its files are served before routing and rate limiting, so loading
// the page does not use up the client's request allowance.
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseCurrentUser();

// The API description is public: the console's API Explorer is built from it.
app.MapOpenApi();
app.MapObservability();
app.MapVersionEndpoint();
app.MapTaskEndpoints();
app.MapAuthEndpoints();
app.MapWebhookEndpoints();

app.Run();
return 0;

// Makes Program visible to the test project (WebApplicationFactory<Program>).
public partial class Program;
