using RealEstate.API.Extensions;
using RealEstate.Application.Contacts.Commands;
using RealEstate.Application.Contacts.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class ContactEndpoints
    {
        public static void MapContactEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/contact", "Contact");

            group.MapPost("/", async (CreateContactCommand command, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<CreateContactCommand, CreateContactResponse>(command, ct);
                return context.CreatedResponse(result);
            })
            .WithName("CreateContact");

            group.MapGet("", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAllContactsQuery, GetAllContactsResponse>(new GetAllContactsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetAllContacts");
        }
    }
}
