using System.Security.Cryptography;
using System.Text;
using RealEstate.API.Extensions;
using RealEstate.API.Logging;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

var cassandraOptions = builder.Configuration
    .GetSection("Cassandra")
    .Get<CassandraSinkOptions>();

var hasCassandraConfig = cassandraOptions is { ContactPoints.Length: > 0 }
    && !string.IsNullOrWhiteSpace(cassandraOptions.Keyspace);

if (!hasCassandraConfig)
{
    Console.WriteLine("[Startup] Cassandra configuration is missing. Cassandra external log sink is disabled.");
}

builder.Host.UseSerilog((context, services, config) =>
{
    config
        .ReadFrom.Configuration(context.Configuration)
        .Filter.ByExcluding(logEvent =>
        {
            if (logEvent.Properties.TryGetValue("RequestPath", out var path)
                || logEvent.Properties.TryGetValue("Path", out path))
            {
                var pathValue = path.ToString();
                return pathValue.Contains("/health", StringComparison.OrdinalIgnoreCase)
                    || pathValue.Contains("/alive", StringComparison.OrdinalIgnoreCase)
                    || pathValue.Contains("/metrics", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        })
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", context.HostingEnvironment.ApplicationName)
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
        .WriteTo.File(
            path: "logs/realestate-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7);

    if (hasCassandraConfig && cassandraOptions is not null)
    {
        config.WriteTo.Cassandra(cassandraOptions);
    }
}, writeToProviders: true);

builder.AddServiceDefaults();

if (!builder.Environment.IsDevelopment())
{
    var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddRealEstateServices(builder.Configuration);
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors("AllowFrontend");

app.UseExceptionHandler();

// OpenAPI & Scalar API docs: open in Development; Basic Auth gated in non-Development when configured
var scalarUsername = app.Configuration["Scalar:Username"];
var scalarPassword = app.Configuration["Scalar:Password"];
var exposeDocs = app.Environment.IsDevelopment()
    || (!string.IsNullOrWhiteSpace(scalarUsername) && !string.IsNullOrWhiteSpace(scalarPassword));

if (exposeDocs)
{
    if (!app.Environment.IsDevelopment())
    {
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/scalar") || context.Request.Path.StartsWithSegments("/openapi"))
            {
                string? authHeader = context.Request.Headers.Authorization;
                if (authHeader is not null && authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var encoded = authHeader["Basic ".Length..].Trim();
                        var credentials = Encoding.UTF8.GetString(Convert.FromBase64String(encoded)).Split(':', 2);
                        if (credentials.Length == 2
                            && CryptographicOperations.FixedTimeEquals(
                                Encoding.UTF8.GetBytes(credentials[0]),
                                Encoding.UTF8.GetBytes(scalarUsername!))
                            && CryptographicOperations.FixedTimeEquals(
                                Encoding.UTF8.GetBytes(credentials[1]),
                                Encoding.UTF8.GetBytes(scalarPassword!)))
                        {
                            await next(context);
                            return;
                        }
                    }
                    catch
                    {
                        // Invalid Base64 auth header; fall through to 401 challenge.
                    }
                }

                context.Response.Headers.WWWAuthenticate = "Basic realm=\"Scalar API Reference\"";
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await next(context);
        });
    }

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();

app.UseRealEstateApplication();

app.MapGet("/api", () => Results.Content(
    "<html><body><h1>Real Estate API is running</h1><p><a href='/scalar'>View API Documentation</a></p></body></html>",
    "text/html"));

app.Run();

public partial class Program { }
