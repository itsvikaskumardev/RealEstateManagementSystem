using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Extensions;
using RealEstate.Application.Documents.Commands;
using RealEstate.Application.Documents.Queries;
using Shared.Cqrs.Abstractions;

namespace RealEstate.API.Endpoints
{
    public static class DocumentEndpoints
    {
        public static void MapDocumentEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/seller/documents", "Documents")
                .RequireAuthorization();

            group.MapGet("/", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetMyDocumentsQuery, List<DocumentDto>>(new GetMyDocumentsQuery(), ct);
                return context.OkResponse(result);
            })
            .WithName("GetMyDocuments");

            group.MapPost("/upload", async ([FromForm] UploadDocumentRequest request, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                if (request.File == null)
                    return context.FailResponse(StatusCodes.Status400BadRequest, "VALIDATION_ERROR", "File is required", "File");

                var result = await dispatcher.SendAsync<UploadDocumentCommand, Guid>(new UploadDocumentCommand
                {
                    DocumentType = request.DocumentType,
                    FileStream = request.File.OpenReadStream(),
                    FileName = request.File.FileName
                }, ct);
                return context.OkResponse(new { documentId = result });
            })
            .DisableAntiforgery()
            .WithName("UploadDocument");

            group.MapPost("/complete-onboarding", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<CompleteOnboardingCommand, bool>(new CompleteOnboardingCommand(), ct);
                return context.OkResponse(result);
            })
            .WithName("CompleteOnboarding");
        }
    }

    public record UploadDocumentRequest
    {
        public string DocumentType { get; init; } = string.Empty;
        public IFormFile? File { get; init; }
    }
}
