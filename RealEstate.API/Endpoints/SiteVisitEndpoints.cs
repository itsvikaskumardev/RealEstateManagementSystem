using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.SiteVisits.Commands;
using RealEstate.Application.SiteVisits.Dto;
using RealEstate.Application.SiteVisits.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class SiteVisitEndpoints
    {
        public static void MapSiteVisitEndpoints(this IEndpointRouteBuilder app)
        {
            var buyerGroup = app.MapApiV1Group("/api/buyer/visits", "Visits")
                .RequireAuthorization(policy => policy.RequireRole("buyer", "Buyer"));

            buyerGroup.MapPost("/schedule", async ([FromBody] ScheduleVisitCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<ScheduleVisitCommand, bool>(command, ct);
                return result
                    ? context.OkResponse(true)
                    : context.FailResponse(StatusCodes.Status400BadRequest, "SCHEDULE_VISIT_FAILED", "Failed to schedule visit.");
            })
            .WithName("ScheduleVisit");

            buyerGroup.MapGet("/", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetBuyerVisitsQuery, List<SiteVisitDto>>(new GetBuyerVisitsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetBuyerVisits");

            var sellerGroup = app.MapApiV1Group("/api/seller/visits", "Visits")
                .RequireAuthorization(policy => policy.RequireRole("seller", "Seller"));

            sellerGroup.MapGet("/", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSellerVisitsQuery, List<SiteVisitDto>>(new GetSellerVisitsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetSellerVisits");

            sellerGroup.MapPatch("/{id:Guid}/status", async (Guid id, [FromBody] UpdateVisitStatusCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var cmd = new UpdateVisitStatusCommand { VisitId = id, Status = command.Status };
                var result = await dispatcher.SendAsync<UpdateVisitStatusCommand, bool>(cmd, ct);
                return result
                    ? context.OkResponse(true)
                    : context.FailResponse(StatusCodes.Status400BadRequest, "UPDATE_VISIT_FAILED", "Failed to update status.");
            })
            .WithName("UpdateVisitStatus");
        }
    }
}
