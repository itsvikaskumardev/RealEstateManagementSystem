using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Auth.Commands;
using RealEstate.Application.Auth.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class AuthEndpoints
    {
        public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/auth", "Auth");

            group.MapPost("/register", async (RegisterUserCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<RegisterUserCommand, RegisterUserResponse>(command, ct);
                return context.CreatedResponse(result);
            })
            .WithName("RegisterUser");

            group.MapPost("/verify-email", async (VerifyEmailCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<VerifyEmailCommand, VerifyEmailResponse>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("VerifyEmail");

            group.MapPost("/login", async (LoginCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<LoginCommand, LoginResponse>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("Login");

            group.MapGet("/me", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetMeQuery, GetMeResponse>(new GetMeQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetMe");

            group.MapPost("/forgot-password", async (ForgotPasswordCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<ForgotPasswordCommand, ForgotPasswordResponse>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("ForgotPassword");

            group.MapPost("/reset-password/{token}", async (string token, ResetPasswordRequestBody body, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<ResetPasswordCommand, ResetPasswordResponse>(new ResetPasswordCommand
                {
                    Token = token,
                    Password = body.Password
                }, ct);
                return context.OkResponse(result);
            })
            .WithName("ResetPassword");

            group.MapPost("/logout", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<LogoutCommand, LogoutResponse>(new LogoutCommand(), ct);
                return context.OkResponse(result);
            })
            .WithName("Logout");

            group.MapPost("/setup-admin", async (SetupFirstAdminCommand command, [FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<SetupFirstAdminCommand, SetupFirstAdminResponse>(command, ct);
                return context.CreatedResponse(result);
            })
            .WithName("SetupFirstAdmin");
        }
    }

    public record ResetPasswordRequestBody(string Password);
}
