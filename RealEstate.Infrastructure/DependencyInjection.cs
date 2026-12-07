using Azure.Core;
using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RealEstate.Application.Common.Background;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Infrastructure.Background;
using RealEstate.Infrastructure.Configuration;
using RealEstate.Infrastructure.Identity;
using RealEstate.Infrastructure.Persistence;
using RealEstate.Infrastructure.Services;

namespace RealEstate.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddScoped<Persistence.Interceptors.AuditableEntityInterceptor>();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            var useDbConnectionAuth = configuration.GetValue<bool>("Azure:DBConnectionAuth");

            if (!useDbConnectionAuth)
            {
                services.AddDbContext<ApplicationDbContext>((sp, options) =>
                {
                    options.UseNpgsql(connectionString);
                    options.AddInterceptors(sp.GetRequiredService<Persistence.Interceptors.AuditableEntityInterceptor>());
                });
            }
            else
            {
                var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
                var successRefreshMinutes = configuration.GetValue<double?>("Azure:TokenSuccessRefreshIntervalMinutes") ?? 10;
                var failureRefreshMinutes = configuration.GetValue<double?>("Azure:TokenFailureRefreshIntervalMinutes") ?? 5;

                dataSourceBuilder.UsePeriodicPasswordProvider(async (_, ct) =>
                {
                    var credentialOptions = new DefaultAzureCredentialOptions();
                    var clientId = configuration["Azure:ManagedIdentityClientId"];
                    if (!string.IsNullOrEmpty(clientId))
                        credentialOptions.ManagedIdentityClientId = clientId;

                    var credential = new DefaultAzureCredential(credentialOptions);
                    var tokenRequestContext = new TokenRequestContext(["https://ossrdbms-aad.database.windows.net/.default"]);
                    var token = await credential.GetTokenAsync(tokenRequestContext, ct);
                    return token.Token;
                }, TimeSpan.FromMinutes(successRefreshMinutes), TimeSpan.FromMinutes(failureRefreshMinutes));

                var dataSource = dataSourceBuilder.Build();
                services.AddSingleton(dataSource);

                services.AddDbContext<ApplicationDbContext>((sp, options) =>
                {
                    options.UseNpgsql(dataSource);
                    options.AddInterceptors(sp.GetRequiredService<Persistence.Interceptors.AuditableEntityInterceptor>());
                });
            }

            services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IJwtTokenService, JwtTokenService>();
            services.AddTransient<IEmailService, EmailService>();
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IFileStorageService, FileStorage>();
            services.AddTransient<IDateTimeProvider, DateTimeProvider>();
            services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
            services.AddHostedService<BackgroundTaskWorker>();

            // Bind Cloudinary settings from appsettings.json
            services.Configure<CloudinarySettings>(configuration.GetSection(CloudinarySettings.SectionName));

            // Configure Authentication & JWT
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]!))
                };
            });

            return services;
        }
    }
}
