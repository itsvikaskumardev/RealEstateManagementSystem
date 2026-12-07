using RealEstate.API.Extensions;
using RealEstate.Application.Wishlist.Commands;
using RealEstate.Application.Wishlist.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class WishlistEndpoints
    {
        public static void MapWishlistEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/wishlist", "Wishlist");

            group.MapPost("/{propertyId:Guid}", async (Guid propertyId, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<AddToWishlistCommand, AddToWishlistResponse>(new AddToWishlistCommand { PropertyId = propertyId }, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("AddToWishlist");

            group.MapGet("/", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetWishlistQuery, List<WishlistItemDto>>(new GetWishlistQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetWishlist");

            group.MapDelete("/{propertyId:Guid}", async (Guid propertyId, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<RemoveFromWishlistCommand, RemoveFromWishlistResponse>(new RemoveFromWishlistCommand { PropertyId = propertyId }, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("RemoveFromWishlist");
        }
    }
}
