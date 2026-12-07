using RealEstate.API.Extensions;
using RealEstate.Application.Chats.Commands;
using RealEstate.Application.Chats.Dto;
using RealEstate.Application.Chats.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class ChatEndpoints
    {
        public static void MapChatEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/chat", "Chats")
                .RequireAuthorization();

            group.MapPost("/start", async (StartOrGetChatCommand command, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<StartOrGetChatCommand, ChatDto>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("StartOrGetChat");

            group.MapPost("/send", async (SendMessageCommand command, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<SendMessageCommand, SendMessageResponse>(command, ct);
                return context.OkResponse(result);
            })
            .WithName("SendMessage");

            group.MapGet("/user", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetUserChatsQuery, List<ChatDto>>(new GetUserChatsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetUserChats");

            group.MapGet("/{chatId:Guid}", async (Guid chatId, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetChatByIdQuery, ChatDetailDto>(new GetChatByIdQuery { ChatId = chatId }, ct);
                return context.OkResponse(result);
            })
            .WithName("GetChatById");

            group.MapDelete("/{chatId:Guid}", async (Guid chatId, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<DeleteChatCommand, DeleteChatResponse>(new DeleteChatCommand { ChatId = chatId }, ct);
                return context.OkResponse(result);
            })
            .WithName("DeleteChat");
        }
    }
}
