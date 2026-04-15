namespace Lafarge.TemplateService.Data.Entities
{
    public class Submission : BaseEntity<Guid>
    {
        public required string TransactionNumber { get; set; }
        public required string FullName { get; set; }
        public required string Email { get; set; }
        public bool IsSubmitted { get; set; }
        public DateTime? SubmittedAt { get; set; }

        public ICollection<SubmissionDocument> Documents { get; set; } = new List<SubmissionDocument>();
    }
}
