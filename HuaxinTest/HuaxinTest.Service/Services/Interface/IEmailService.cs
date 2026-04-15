namespace Lafarge.TemplateService.Business.Services.Interface
{
    public interface IEmailService
    {
        Task SendAsync(string toEmail, string subject, string body, IEnumerable<EmailAttachment> attachments, CancellationToken cancellationToken = default);
    }
}
