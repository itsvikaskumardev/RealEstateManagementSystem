using Asp.Versioning;
using FluentValidation;
using RealEstate.Admin.Application;
using RealEstate.Analytics.Application;
using RealEstate.API.Health;
using RealEstate.API.Services;
using RealEstate.Application.Common.Behaviors;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Auth.Application;
using RealEstate.Buyer.Application;
using RealEstate.Chats.Application;
using RealEstate.Contacts.Application;
using RealEstate.Documents.Application;
using RealEstate.Infrastructure;
using RealEstate.Inquiries.Application;
using RealEstate.Notifications.Application;
using RealEstate.Property.Application;
using RealEstate.PropertyOffers.Application;
using RealEstate.SavedSearches.Application;
using RealEstate.SiteVisits.Application;
using RealEstate.Users.Application;
using RealEstate.Wishlist.Application;
using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Dispatching;
using Shared.Cqrs.Handlers;
using System.Reflection;

namespace RealEstate.API.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddRealEstateServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            Assembly[] moduleAssemblies =
            [
                AdminApplicationAssembly.Instance,
                AnalyticsApplicationAssembly.Instance,
                AuthApplicationAssembly.Instance,
                BuyerApplicationAssembly.Instance,
                ChatsApplicationAssembly.Instance,
                ContactsApplicationAssembly.Instance,
                DocumentsApplicationAssembly.Instance,
                InquiriesApplicationAssembly.Instance,
                NotificationsApplicationAssembly.Instance,
                PropertyApplicationAssembly.Instance,
                PropertyOffersApplicationAssembly.Instance,
                SavedSearchesApplicationAssembly.Instance,
                SiteVisitsApplicationAssembly.Instance,
                UsersApplicationAssembly.Instance,
                WishlistApplicationAssembly.Instance,
            ];

            foreach (var assembly in moduleAssemblies)
            {
                services.AddValidatorsFromAssembly(assembly);
            }

            services.Scan(scan => scan
                .FromAssemblies(moduleAssemblies)
                .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<>))).AsImplementedInterfaces().WithScopedLifetime()
                .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<,>))).AsImplementedInterfaces().WithScopedLifetime()
                .AddClasses(c => c.AssignableTo(typeof(IQueryHandler<,>))).AsImplementedInterfaces().WithScopedLifetime());

            services.AddScoped<IDispatcher, Dispatcher>();
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;
                options.ApiVersionReader = ApiVersionReader.Combine(
                    new HeaderApiVersionReader("X-Api-Version"),
                    new QueryStringApiVersionReader("api-version"));
            });

            var configuredOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            var clientUrl = configuration["ClientUrl"];
            var allowedOrigins = configuredOrigins
                .Concat(string.IsNullOrWhiteSpace(clientUrl) ? [] : [clientUrl])
                .Concat(["http://localhost:5173", "http://localhost:5174", "http://127.0.0.1:5173"])
                .Select(origin => origin.Trim().TrimEnd('/'))
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials()
                          .WithExposedHeaders("X-Request-ID");
                });
            });

            services.AddInfrastructure(configuration);

            services.AddHealthChecks()
                .AddCheck<DatabaseHealthCheck>("postgresql", tags: ["ready"]);

            services.AddExceptionHandler<Middleware.GlobalExceptionHandler>();
            services.AddProblemDetails();

            services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy =>
                    policy.RequireRole("admin", "Admin"));
            });

            services.AddHttpContextAccessor();
            services.AddSignalR();
            services.AddScoped<IChatNotificationService, ChatNotificationService>();
            services.AddScoped<IGlobalNotificationService, GlobalNotificationService>();
            services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
            {
                options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });

            return services;
        }
    }
}
