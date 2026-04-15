namespace Lafarge.TemplateService.Business.Services.Interface
{
    public interface ISubmissionService
    {
        Task<string> StartAsync(string fullName, string email, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SubmissionDocumentListItem>> UploadDocumentsAsync(string transactionNumber, IReadOnlyList<IUploadedFile> files, CancellationToken cancellationToken = default);
        Task SubmitAsync(string transactionNumber, string? email, CancellationToken cancellationToken = default);
        Task<SubmissionLookupResult> LookupAsync(string email, string transactionNumber, CancellationToken cancellationToken = default);
        Task<SubmissionDocumentDownload> GetDocumentAsync(string transactionNumber, Guid documentId, string email, CancellationToken cancellationToken = default);
    }

    public record SubmissionDocumentListItem(Guid Id, string Title, long SizeBytes, DateTime UploadedAt);

    public record SubmissionLookupResult(
        string FullName,
        string Email,
        string TransactionNumber,
        bool IsSubmitted,
        DateTime? SubmittedAt,
        IReadOnlyList<SubmissionDocumentListItem> Documents);

    public record SubmissionDocumentDownload(Stream Content, string ContentType, string FileName);
}

