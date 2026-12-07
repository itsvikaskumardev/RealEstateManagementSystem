using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Notifications.Commands;
using RealEstate.Application.Notifications.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class NotificationEndpoints
    {
        public static void MapNotificationEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/notifications", "Notifications")
                .RequireAuthorization();

            group.MapGet("/", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetMyNotificationsQuery, List<NotificationDto>>(new GetMyNotificationsQuery(), ct);
                return context.OkResponse(result);
            });

            group.MapPut("/mark-read", async ([FromQuery] Guid? id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                await dispatcher.SendAsync(new MarkNotificationsAsReadCommand(id), ct);
                return context.OkResponse<object?>(null);
            });
        }
    }
}
