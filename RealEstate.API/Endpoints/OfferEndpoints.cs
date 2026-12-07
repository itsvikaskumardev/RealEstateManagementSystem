using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.PropertyOffers.Commands;
using RealEstate.Application.PropertyOffers.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public record CreateOfferRequest(Guid PropertyId, decimal OfferAmount, string Message);
    public record UpdateOfferRequest(string Status);

    public static class OfferEndpoints
    {
        public static void MapOfferEndpoints(this IEndpointRouteBuilder app)
        {
            var buyerGroup = app.MapApiV1Group("/api/buyer/offers", "Offers")
                .RequireAuthorization(policy => policy.RequireRole("buyer", "Buyer"));

            buyerGroup.MapPost("/", async ([FromBody] CreateOfferRequest req, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<CreateOfferCommand, Guid>(new CreateOfferCommand(req.PropertyId, req.OfferAmount, req.Message), ct);
                return context.OkResponse(new { offerId = result });
            });

            buyerGroup.MapGet("/", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetBuyerOffersQuery, List<OfferDto>>(new GetBuyerOffersQuery(), ct);
                return context.OkResponse(result);
            });

            var sellerGroup = app.MapApiV1Group("/api/seller/offers", "Offers")
                .RequireAuthorization(policy => policy.RequireRole("seller", "Seller"));

            sellerGroup.MapGet("/", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSellerOffersQuery, List<OfferDto>>(new GetSellerOffersQuery(), ct);
                return context.OkResponse(result);
            });

            sellerGroup.MapPut("/{id:Guid}/status", async (Guid id, [FromBody] UpdateOfferRequest req, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                await dispatcher.SendAsync(new UpdateOfferStatusCommand(id, req.Status), ct);
                return context.OkResponse<object?>(null);
            });
        }
    }
}
