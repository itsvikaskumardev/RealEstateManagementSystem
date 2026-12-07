using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Dto;
using RealEstate.API.Extensions;
using RealEstate.Application.Users.Commands;
using RealEstate.Application.Users.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class UserEndpoints
    {
        public static void MapUserEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/user", "Users");

            group.MapGet("/profile", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetProfileQuery, GetProfileResponse>(new GetProfileQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetProfile");

            group.MapGet("/public/{id:Guid}", async (Guid id, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetPublicProfileQuery, GetPublicProfileResponse>(new GetPublicProfileQuery { UserId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("GetPublicProfile");

            group.MapPut("/profile", async ([FromForm] UpdateProfileRequest request, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var command = new UpdateProfileCommand
                {
                    Name = request.Name,
                    Phone = request.Phone,
                    Address = request.Address,
                    RemoveProfilePic = request.RemoveProfilePic,
                    ProfilePicStream = request.ProfilePic?.OpenReadStream(),
                    ProfilePicFileName = request.ProfilePic?.FileName
                };

                var result = await dispatcher.SendAsync<UpdateProfileCommand, UpdateProfileResponse>(command, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithName("UpdateProfile");
        }
    }
}
