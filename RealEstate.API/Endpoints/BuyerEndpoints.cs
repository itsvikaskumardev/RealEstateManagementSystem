using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Buyer.Commands;
using RealEstate.Application.Buyer.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public class PurchaseRequestDto
    {
        public bool UseApprovedOfferPrice { get; set; }
    }

    public static class BuyerEndpoints
    {
        public static void MapBuyerEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/buyer", "Buyer")
                .RequireAuthorization(policy => policy.RequireRole("buyer", "Buyer"));

            group.MapGet("/dashboard", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetBuyerDashboardQuery, BuyerDashboardDto>(new GetBuyerDashboardQuery(), ct);
                return context.OkResponse(result);
            });

            group.MapPost("/purchase/{id:Guid}", async (Guid id, [FromBody] PurchaseRequestDto request, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<PurchasePropertyCommand, Guid?>(new PurchasePropertyCommand(id, request.UseApprovedOfferPrice), ct);
                if (result == null)
                    return context.FailResponse(StatusCodes.Status400BadRequest, "PURCHASE_FAILED", "Purchase failed.");

                return context.OkResponse(new { transactionId = result });
            })
            .WithName("PurchaseProperty");

            group.MapGet("/invoice/{id:Guid}", async (Guid id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var html = await dispatcher.QueryAsync<GetTransactionInvoiceHtmlQuery, string?>(new GetTransactionInvoiceHtmlQuery(id), ct);
                if (html == null)
                    return context.FailResponse(StatusCodes.Status404NotFound, "NOT_FOUND", "Invoice not found or unauthorized.");

                return Results.Text(html, "text/html");
            })
            .WithName("GetInvoiceHtml");
        }
    }
}
