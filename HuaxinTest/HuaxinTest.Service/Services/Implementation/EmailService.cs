using HuaxinTest.Configuration;
using Lafarge.TemplateService.Business.Services.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace Lafarge.TemplateService.Business.Services.Implementation
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toEmail, string subject, string body, IEnumerable<EmailAttachment> attachments, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                throw new ValidationServiceException("Recipient email address is required.");
            }

            var fromAddress = ResolveFromAddress();
            var fromName = string.IsNullOrWhiteSpace(_settings.FromName) ? null : _settings.FromName;

            using var message = new MailMessage
            {
                From = new MailAddress(fromAddress, fromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };

            try
            {
                message.To.Add(new MailAddress(toEmail));
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException)
            {
                throw new ValidationServiceException("Recipient email address is invalid.");
            }

            foreach (var attachment in attachments)
            {
                var stream = new MemoryStream(attachment.Content);
                message.Attachments.Add(new Attachment(stream, attachment.FileName, attachment.ContentType));
            }

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            try
            {
                await client.SendMailAsync(message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
                throw;
            }
        }

        private string ResolveFromAddress()
        {
            var candidate = (_settings.FromAddress ?? string.Empty).Trim();
            if (IsValidEmail(candidate))
            {
                return candidate;
            }

            var usernameCandidate = (_settings.Username ?? string.Empty).Trim();
            if (IsValidEmail(usernameCandidate))
            {
                return usernameCandidate;
            }

            throw new ConfigurationServiceException("EmailSettings.FromAddress must be a valid email address (or EmailSettings.Username must be a valid email).");
        }

        private static bool IsValidEmail(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            try
            {
                _ = new MailAddress(value);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
