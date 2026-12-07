using RealEstate.API.Extensions;
using RealEstate.Application.Inquiries.Commands;
using RealEstate.Application.Inquiries.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class InquiryEndpoints
    {
        public static void MapInquiryEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/inquiry", "Inquiries");

            group.MapPost("/", async (SendInquiryCommand command, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<SendInquiryCommand, SendInquiryResponse>(command, ct);
                return context.CreatedResponse(result);
            })
            .RequireAuthorization()
            .WithName("SendInquiry");

            group.MapGet("/seller", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSellerInquiriesQuery, GetSellerInquiriesResponse>(new GetSellerInquiriesQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetSellerInquiries");

            group.MapGet("/my", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetBuyerInquiriesQuery, GetBuyerInquiriesResponse>(new GetBuyerInquiriesQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetBuyerInquiries");

            group.MapPatch("/{id:Guid}/read", async (Guid id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<MarkInquiryAsReadCommand, MarkInquiryAsReadResponse>(new MarkInquiryAsReadCommand { InquiryId = id }, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("MarkInquiryAsRead");
        }
    }
}
