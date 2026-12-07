using Asp.Versioning;

namespace RealEstate.API.Extensions
{
    public static class EndpointRouteBuilderExtensions
    {
        public static RouteGroupBuilder MapApiV1Group(
            this IEndpointRouteBuilder app,
            string prefix,
            string tag)
        {
            var apiVersionSet = app.NewApiVersionSet()
                .HasApiVersion(new ApiVersion(1, 0))
                .ReportApiVersions()
                .Build();

            return app.MapGroup(prefix)
                .WithApiVersionSet(apiVersionSet)
                .HasApiVersion(new ApiVersion(1, 0))
                .WithTags(tag);
        }
    }
}
