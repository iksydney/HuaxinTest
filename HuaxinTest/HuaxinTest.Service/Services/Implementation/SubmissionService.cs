using Lafarge.TemplateService.Business.Services.Interface;
using Lafarge.TemplateService.Data.DataAccess;
using Lafarge.TemplateService.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Lafarge.TemplateService.Business.Services.Implementation
{
    public class SubmissionService : ISubmissionService
    {
        private readonly AppDbContext _db;
        private readonly IFileStorage _fileStorage;
        private readonly IEmailService _emailService;

        public SubmissionService(AppDbContext db, IFileStorage fileStorage, IEmailService emailService)
        {
            _db = db;
            _fileStorage = fileStorage;
            _emailService = emailService;
        }

        public async Task<string> StartAsync(string fullName, string email, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                throw new ValidationServiceException("FullName and Email are required.");
            }

            var transactionNumber = await GenerateUniqueTransactionNumberAsync(cancellationToken);

            var submission = new Submission
            {
                Id = Guid.NewGuid(),
                TransactionNumber = transactionNumber,
                FullName = fullName.Trim(),
                Email = email.Trim(),
                IsSubmitted = false
            };

            _db.Submissions.Add(submission);
            await _db.SaveChangesAsync(cancellationToken);

            return transactionNumber;
        }

        public async Task<IReadOnlyList<SubmissionDocumentListItem>> UploadDocumentsAsync(string transactionNumber, IReadOnlyList<IUploadedFile> files, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(transactionNumber))
            {
                throw new ValidationServiceException("Transaction number is required.");
            }

            var submission = await _db.Submissions.FirstOrDefaultAsync(x => x.TransactionNumber == transactionNumber, cancellationToken);
            if (submission == null)
            {
                throw new NotFoundServiceException("Transaction number not found.");
            }

            if (submission.IsSubmitted)
            {
                throw new ValidationServiceException("This transaction has already been submitted.");
            }

            if (files == null || files.Count == 0)
            {
                throw new ValidationServiceException("At least one file is required.");
            }

            foreach (var file in files)
            {
                if (file.Length <= 0)
                {
                    continue;
                }

                var safeOriginalName = Path.GetFileName(file.FileName);
                var storedFileName = $"{Guid.NewGuid():N}_{safeOriginalName}";
                var storagePath = Path.Combine(submission.TransactionNumber, storedFileName);

                await using (var stream = file.OpenReadStream())
                {
                    await _fileStorage.SaveAsync(storagePath, stream, cancellationToken);
                }

                var document = new SubmissionDocument
                {
                    Id = Guid.NewGuid(),
                    SubmissionId = submission.Id,
                    Title = safeOriginalName,
                    OriginalFileName = safeOriginalName,
                    ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType!,
                    SizeBytes = file.Length,
                    StoragePath = storagePath
                };

                _db.SubmissionDocuments.Add(document);
            }

            await _db.SaveChangesAsync(cancellationToken);

            var docs = await _db.SubmissionDocuments
                .Where(x => x.SubmissionId == submission.Id)
                .OrderByDescending(x => x.UploadedAt)
                .Select(x => new SubmissionDocumentListItem(x.Id, x.Title, x.SizeBytes, x.UploadedAt))
                .ToListAsync(cancellationToken);

            return docs;
        }

        public async Task SubmitAsync(string transactionNumber, string? email, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(transactionNumber))
            {
                throw new ValidationServiceException("Transaction number is required.");
            }

            var submission = await _db.Submissions
                .Include(x => x.Documents)
                .FirstOrDefaultAsync(x => x.TransactionNumber == transactionNumber, cancellationToken);

            if (submission == null)
            {
                throw new NotFoundServiceException("Transaction number not found.");
            }

            if (!string.IsNullOrWhiteSpace(email) && !string.Equals(email.Trim(), submission.Email, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationServiceException("Email address does not match this transaction number.");
            }

            if (submission.IsSubmitted)
            {
                throw new ValidationServiceException("This transaction has already been submitted.");
            }

            if (submission.Documents.Count == 0)
            {
                throw new ValidationServiceException("No documents uploaded for this transaction.");
            }

            var attachments = new List<EmailAttachment>();
            foreach (var doc in submission.Documents.OrderBy(x => x.UploadedAt))
            {
                if (!_fileStorage.Exists(doc.StoragePath))
                {
                    throw new InvalidOperationException($"Missing stored file for document: {doc.Title}");
                }

                var bytes = await _fileStorage.ReadAllBytesAsync(doc.StoragePath, cancellationToken);
                attachments.Add(new EmailAttachment(doc.OriginalFileName, doc.ContentType, bytes));
            }

            var subject = $"Your uploaded documents (Transaction {submission.TransactionNumber})";
            var body = $"Hello {submission.FullName},\n\nAttached are the documents you uploaded.\n\nTransaction Number: {submission.TransactionNumber}\n";

            await _emailService.SendAsync(submission.Email, subject, body, attachments, cancellationToken);

            submission.IsSubmitted = true;
            submission.SubmittedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task<SubmissionLookupResult> LookupAsync(string email, string transactionNumber, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(transactionNumber))
            {
                throw new ValidationServiceException("Email and transactionNumber are required.");
            }

            var normalizedEmail = email.Trim().ToLower();
            var normalizedTransactionNumber = transactionNumber.Trim();

            var submission = await _db.Submissions
                .Include(x => x.Documents)
                .FirstOrDefaultAsync(
                    x => x.TransactionNumber == normalizedTransactionNumber && x.Email.ToLower() == normalizedEmail,
                    cancellationToken);

            if (submission == null)
            {
                throw new NotFoundServiceException("Invalid email address or transaction number.");
            }

            var docs = submission.Documents
                .OrderByDescending(x => x.UploadedAt)
                .Select(x => new SubmissionDocumentListItem(x.Id, x.Title, x.SizeBytes, x.UploadedAt))
                .ToList();

            return new SubmissionLookupResult(
                submission.FullName,
                submission.Email,
                submission.TransactionNumber,
                submission.IsSubmitted,
                submission.SubmittedAt,
                docs);
        }

        public async Task<SubmissionDocumentDownload> GetDocumentAsync(string transactionNumber, Guid documentId, string email, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ValidationServiceException("Email is required.");
            }

            var doc = await _db.SubmissionDocuments
                .Include(x => x.Submission)
                .FirstOrDefaultAsync(x => x.Id == documentId && x.Submission!.TransactionNumber == transactionNumber, cancellationToken);

            if (doc?.Submission == null)
            {
                throw new NotFoundServiceException("Document not found.");
            }

            if (!string.Equals(doc.Submission.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new NotFoundServiceException("Document not found.");
            }

            if (!_fileStorage.Exists(doc.StoragePath))
            {
                throw new NotFoundServiceException("Stored file not found.");
            }

            var stream = _fileStorage.OpenRead(doc.StoragePath);
            return new SubmissionDocumentDownload(stream, doc.ContentType, doc.OriginalFileName);
        }

        private async Task<string> GenerateUniqueTransactionNumberAsync(CancellationToken cancellationToken)
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var candidate = "HX-" + GenerateCode(12);
                var exists = await _db.Submissions.AnyAsync(x => x.TransactionNumber == candidate, cancellationToken);
                if (!exists)
                {
                    return candidate;
                }
            }

            return "HX-" + Guid.NewGuid().ToString("N");
        }

        private static string GenerateCode(int length)
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var bytes = RandomNumberGenerator.GetBytes(length);
            var chars = new char[length];
            for (var i = 0; i < length; i++)
            {
                chars[i] = alphabet[bytes[i] % alphabet.Length];
            }
            return new string(chars);
        }
    }
}

