using Lafarge.TemplateService.Business.Services.Implementation;
using Lafarge.TemplateService.Business.Services.Interface;
using Lafarge.TemplateService.Data.DataAccess;
using Lafarge.TemplateService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HuaxinTest.Tests
{
    public class SubmissionServiceTests
    {
        [Fact]
        public async Task StartAsync_requires_fullName_and_email()
        {
            await using var db = CreateDb();
            var service = CreateService(db);

            await Assert.ThrowsAsync<ValidationServiceException>(() => service.StartAsync("", "test@example.com"));
            await Assert.ThrowsAsync<ValidationServiceException>(() => service.StartAsync("Test User", ""));
        }

        [Fact]
        public async Task StartAsync_creates_submission_and_returns_transaction_number()
        {
            await using var db = CreateDb();
            var service = CreateService(db);

            var tx = await service.StartAsync("Test User", "test@example.com");

            Assert.StartsWith("HX-", tx);
            var submission = await db.Submissions.SingleAsync(x => x.TransactionNumber == tx);
            Assert.Equal("Test User", submission.FullName);
            Assert.Equal("test@example.com", submission.Email);
            Assert.False(submission.IsSubmitted);
        }

        [Fact]
        public async Task UploadDocumentsAsync_requires_existing_transaction()
        {
            await using var db = CreateDb();
            var service = CreateService(db);

            var file = new TestUploadedFile("doc1.pdf", "application/pdf", new byte[] { 1, 2, 3 });
            await Assert.ThrowsAsync<NotFoundServiceException>(() => service.UploadDocumentsAsync("HX-DOESNOTEXIST", new[] { file }));
        }

        [Fact]
        public async Task UploadDocumentsAsync_uses_filename_as_title()
        {
            await using var db = CreateDb();
            var fileStorage = new InMemoryFileStorage();
            var emailService = new CapturingEmailService();
            var service = new SubmissionService(db, fileStorage, emailService);

            var tx = await service.StartAsync("Test User", "test@example.com");

            var file = new TestUploadedFile("image.png", "image/png", new byte[] { 10, 20, 30 });
            var docs = await service.UploadDocumentsAsync(tx, new[] { file });

            Assert.Single(docs);
            Assert.Equal("image.png", docs[0].Title);

            var stored = await db.SubmissionDocuments.Include(x => x.Submission).SingleAsync(x => x.Submission!.TransactionNumber == tx);
            Assert.Equal("image.png", stored.Title);
            Assert.True(fileStorage.Exists(stored.StoragePath));
        }

        [Fact]
        public async Task SubmitAsync_requires_documents()
        {
            await using var db = CreateDb();
            var service = CreateService(db);

            var tx = await service.StartAsync("Test User", "test@example.com");
            await Assert.ThrowsAsync<ValidationServiceException>(() => service.SubmitAsync(tx, "test@example.com"));
        }

        [Fact]
        public async Task SubmitAsync_rejects_mismatched_email()
        {
            await using var db = CreateDb();
            var fileStorage = new InMemoryFileStorage();
            var emailService = new CapturingEmailService();
            var service = new SubmissionService(db, fileStorage, emailService);

            var tx = await service.StartAsync("Test User", "test@example.com");
            await service.UploadDocumentsAsync(tx, new[] { new TestUploadedFile("doc.txt", "text/plain", new byte[] { 1 }) });

            await Assert.ThrowsAsync<ValidationServiceException>(() => service.SubmitAsync(tx, "other@example.com"));
        }

        [Fact]
        public async Task SubmitAsync_sends_email_and_marks_submission_submitted()
        {
            await using var db = CreateDb();
            var fileStorage = new InMemoryFileStorage();
            var emailService = new CapturingEmailService();
            var service = new SubmissionService(db, fileStorage, emailService);

            var tx = await service.StartAsync("Test User", "test@example.com");
            await service.UploadDocumentsAsync(tx, new[] { new TestUploadedFile("doc.txt", "text/plain", new byte[] { 1, 2 }) });

            await service.SubmitAsync(tx, "test@example.com");

            Assert.Equal("test@example.com", emailService.LastToEmail);
            Assert.NotNull(emailService.LastAttachments);
            Assert.Single(emailService.LastAttachments!);

            var submission = await db.Submissions.SingleAsync(x => x.TransactionNumber == tx);
            Assert.True(submission.IsSubmitted);
            Assert.NotNull(submission.SubmittedAt);
        }

        [Fact]
        public async Task LookupAsync_returns_error_for_invalid_combination()
        {
            await using var db = CreateDb();
            var service = CreateService(db);

            await Assert.ThrowsAsync<NotFoundServiceException>(() => service.LookupAsync("test@example.com", "HX-INVALID"));
        }

        [Fact]
        public async Task GetDocumentAsync_requires_matching_email_and_returns_stream()
        {
            await using var db = CreateDb();
            var fileStorage = new InMemoryFileStorage();
            var emailService = new CapturingEmailService();
            var service = new SubmissionService(db, fileStorage, emailService);

            var tx = await service.StartAsync("Test User", "test@example.com");
            await service.UploadDocumentsAsync(tx, new[] { new TestUploadedFile("doc.txt", "text/plain", new byte[] { 9, 8, 7 }) });

            var document = await db.SubmissionDocuments.Include(x => x.Submission).SingleAsync(x => x.Submission!.TransactionNumber == tx);

            await Assert.ThrowsAsync<NotFoundServiceException>(() => service.GetDocumentAsync(tx, document.Id, "other@example.com"));

            var download = await service.GetDocumentAsync(tx, document.Id, "test@example.com");
            Assert.Equal("text/plain", download.ContentType);
            Assert.Equal("doc.txt", download.FileName);

            using var ms = new MemoryStream();
            await download.Content.CopyToAsync(ms);
            Assert.Equal(new byte[] { 9, 8, 7 }, ms.ToArray());
        }

        private static AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            return new AppDbContext(options);
        }

        private static SubmissionService CreateService(AppDbContext db)
        {
            return new SubmissionService(db, new InMemoryFileStorage(), new CapturingEmailService());
        }

        private sealed class CapturingEmailService : IEmailService
        {
            public string? LastToEmail { get; private set; }
            public IReadOnlyList<EmailAttachment>? LastAttachments { get; private set; }

            public Task SendAsync(string toEmail, string subject, string body, IEnumerable<EmailAttachment> attachments, CancellationToken cancellationToken = default)
            {
                LastToEmail = toEmail;
                LastAttachments = attachments.ToList();
                return Task.CompletedTask;
            }
        }

        private sealed class InMemoryFileStorage : IFileStorage
        {
            private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);

            public Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
            {
                using var ms = new MemoryStream();
                content.CopyTo(ms);
                _files[Normalize(relativePath)] = ms.ToArray();
                return Task.CompletedTask;
            }

            public Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_files[Normalize(relativePath)]);
            }

            public Stream OpenRead(string relativePath)
            {
                return new MemoryStream(_files[Normalize(relativePath)], writable: false);
            }

            public bool Exists(string relativePath)
            {
                return _files.ContainsKey(Normalize(relativePath));
            }

            private static string Normalize(string path) => path.Replace('\\', '/');
        }

        private sealed class TestUploadedFile : IUploadedFile
        {
            private readonly byte[] _bytes;

            public TestUploadedFile(string fileName, string? contentType, byte[] bytes)
            {
                FileName = fileName;
                ContentType = contentType;
                _bytes = bytes;
            }

            public string FileName { get; }
            public string? ContentType { get; }
            public long Length => _bytes.Length;
            public Stream OpenReadStream() => new MemoryStream(_bytes, writable: false);
        }
    }
}
