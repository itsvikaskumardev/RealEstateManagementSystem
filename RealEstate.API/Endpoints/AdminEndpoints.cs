using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Admin.Commands;
using RealEstate.Application.Admin.Dto;
using RealEstate.Application.Admin.Queries;
using RealEstate.Application.Common.Models;
using RealEstate.Application.Property.Dto;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class AdminEndpoints
    {
        public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/admin", "Admin")
                .RequireAuthorization("AdminOnly");

            group.MapPost("/admins", async (CreateAdminCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<CreateAdminCommand, CreateAdminResponse>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("CreateAdmin");

            group.MapGet("/admins", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAdminsQuery, GetAdminsResponse>(new GetAdminsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetAdmins");

            group.MapGet("/users", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAllUsersQuery, GetAllUsersResponse>(new GetAllUsersQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetAllUsers");

            group.MapPatch("/users/{id:Guid}/block", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<BlockUserCommand, BlockUserResponse>(new BlockUserCommand { UserId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("BlockUser");

            group.MapGet("/properties", async ([AsParameters] GetAllPropertiesQuery query, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAllPropertiesQuery, PaginatedList<PropertyDto>>(query, ct);
                return context.OkResponse(result);
            })
            .WithName("GetAllProperties");

            group.MapGet("/inquiries", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAllInquiriesQuery, GetAllInquiriesResponse>(new GetAllInquiriesQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetAllInquiries");

            group.MapGet("/stats", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetDashboardStatsQuery, DashboardStatsDto>(new GetDashboardStatsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetDashboardStats");

            group.MapGet("/system-health", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSystemHealthQuery, SystemHealthDto>(new GetSystemHealthQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetSystemHealth");

            group.MapGet("/pending-sellers", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetPendingSellersQuery, GetPendingSellersResponse>(new GetPendingSellersQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetPendingSellers");

            group.MapPatch("/approve-seller/{id:Guid}", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<ApproveSellerCommand, ApproveSellerResponse>(new ApproveSellerCommand { SellerId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("ApproveSeller");

            group.MapDelete("/users/{id:Guid}", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<DeleteUserCommand, DeleteUserResponse>(new DeleteUserCommand { UserId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("DeleteUser");

            group.MapDelete("/properties/{id:Guid}", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<DeletePropertyCommand, DeletePropertyResponse>(new DeletePropertyCommand { PropertyId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("DeleteProperty");

            group.MapPatch("/properties/{id:Guid}/verify", async (Guid id, [FromBody] VerifyPropertyRequest request, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<VerifyPropertyCommand, bool>(new VerifyPropertyCommand(id, request.Approve), ct);
                return context.OkResponse(result);
            })
            .WithName("VerifyProperty");

            group.MapGet("/seller/documents/{documentId:Guid}/view", async (Guid documentId, [FromServices] IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<ViewDocumentQuery, DocumentStreamResponse>(new ViewDocumentQuery(documentId), ct);
                return Results.Stream(result.Stream, result.ContentType);
            })
            .WithName("ViewDocument");

            group.MapPatch("/seller/documents/{documentId:Guid}/verify", async (Guid documentId, [FromBody] VerifyDocumentRequest request, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<VerifyDocumentCommand, bool>(new VerifyDocumentCommand { DocumentId = documentId, Approve = request.Approve }, ct);
                return context.OkResponse(result);
            })
            .WithName("VerifyDocument");
        }
    }

    public record VerifyPropertyRequest(bool Approve);
    public record VerifyDocumentRequest(bool Approve);
}
