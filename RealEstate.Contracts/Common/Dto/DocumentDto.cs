namespace RealEstate.Application.Documents.Queries
{
    public record DocumentDto(
        Guid Id,
        string DocumentType,
        string DocumentName,
        string FileUrl,
        string Status,
        DateTimeOffset? UploadedAt,
        DateTimeOffset? VerifiedAt);
}
