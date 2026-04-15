using HuaxinTest.Configuration;
using Lafarge.TemplateService.Business.Services.Implementation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace HuaxinTest.Tests
{
    public class EmailServiceTests
    {
        [Fact]
        public async Task SendAsync_throws_configuration_exception_when_from_is_invalid_and_username_is_invalid()
        {
            var settings = Options.Create(new EmailSettings
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "not-an-email",
                Password = "x",
                FromAddress = "Huaxin Test",
                FromName = "HuaxinTest",
                EnableSsl = true
            });

            var service = new EmailService(settings, NullLogger<EmailService>.Instance);

            await Assert.ThrowsAsync<ConfigurationServiceException>(() =>
                service.SendAsync("test@example.com", "subject", "body", Array.Empty<Lafarge.TemplateService.Business.Services.Interface.EmailAttachment>()));
        }

        [Fact]
        public async Task SendAsync_throws_validation_exception_when_to_email_is_invalid()
        {
            var settings = Options.Create(new EmailSettings
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "ecogreenzest@gmail.com",
                Password = "x",
                FromAddress = "Huaxin Test",
                FromName = "HuaxinTest",
                EnableSsl = true
            });

            var service = new EmailService(settings, NullLogger<EmailService>.Instance);

            await Assert.ThrowsAsync<ValidationServiceException>(() =>
                service.SendAsync("", "subject", "body", Array.Empty<Lafarge.TemplateService.Business.Services.Interface.EmailAttachment>()));
        }
    }
}

