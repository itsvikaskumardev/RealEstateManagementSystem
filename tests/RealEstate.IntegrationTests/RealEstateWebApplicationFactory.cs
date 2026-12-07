using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RealEstate.Infrastructure.Persistence;
using RealEstate.Infrastructure.Persistence.Interceptors;

namespace RealEstate.IntegrationTests
{
    public sealed class RealEstateWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"RealEstateIntegrationDb_{Guid.NewGuid():N}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Azure:DBConnectionAuth"] = "false",
                    ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=test;Username=test;Password=test",
                    ["Jwt:SecretKey"] = "integration-test-super-secret-key-min-32-chars",
                    ["Jwt:Issuer"] = "RealEstateTestIssuer",
                    ["Jwt:Audience"] = "RealEstateTestAudience"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

                services.AddDbContext<ApplicationDbContext>((sp, options) =>
                {
                    options.UseInMemoryDatabase(_databaseName);
                    options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
                });
            });
        }
    }
}
