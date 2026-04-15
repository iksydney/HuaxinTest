namespace Lafarge.TemplateService.Data.Entities
{
    public class SubmissionDocument : BaseEntity<Guid>
    {
        public Guid SubmissionId { get; set; }
        public required string Title { get; set; }
        public required string OriginalFileName { get; set; }
        public required string ContentType { get; set; }
        public long SizeBytes { get; set; }
        public required string StoragePath { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public Submission? Submission { get; set; }
    }
}
