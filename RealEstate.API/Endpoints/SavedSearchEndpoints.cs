using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Property.Dto;
using RealEstate.Application.SavedSearches.Commands;
using RealEstate.Application.SavedSearches.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class SavedSearchEndpoints
    {
        public static void MapSavedSearchEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/buyer/saved-searches", "Saved-Searches")
                .RequireAuthorization(policy => policy.RequireRole("buyer", "Buyer"));

            group.MapPost("/", async ([FromBody] CreateSavedSearchCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<CreateSavedSearchCommand, bool>(command, ct);
                return result
                    ? context.OkResponse(true)
                    : context.FailResponse(StatusCodes.Status400BadRequest, "SAVE_SEARCH_FAILED", "Failed to save search.");
            })
            .WithName("CreateSavedSearch");

            group.MapGet("/", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSavedSearchesQuery, List<SavedSearchDto>>(new GetSavedSearchesQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetSavedSearches");

            group.MapGet("/{id:Guid}/matches", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetMatchingPropertiesQuery, List<PropertyDto>>(new GetMatchingPropertiesQuery(id), ct);
                return context.OkResponse(result);
            })
            .WithName("GetMatchingProperties");
        }
    }
}
