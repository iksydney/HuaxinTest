using Lafarge.TemplateService.Business.Services.Implementation;
using Lafarge.TemplateService.Business.Services.Interface;
using Microsoft.AspNetCore.Mvc;

namespace Lafarge.TemplateService.API.Controllers
{
    [ApiController]
    [Route("api/submissions")]
    public class SubmissionsController : ControllerBase
    {
        private readonly ISubmissionService _submissionService;

        public SubmissionsController(ISubmissionService submissionService)
        {
            _submissionService = submissionService;
        }

        [HttpPost("start")]
        public async Task<ActionResult<StartSubmissionResponse>> Start([FromBody] StartSubmissionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var transactionNumber = await _submissionService.StartAsync(request.FullName, request.Email, cancellationToken);
                return Ok(new StartSubmissionResponse(transactionNumber));
            }
            catch (ValidationServiceException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{transactionNumber}/documents")]
        [RequestSizeLimit(1024L * 1024L * 200L)]
        public async Task<ActionResult<IReadOnlyList<DocumentListItem>>> UploadDocuments([FromRoute] string transactionNumber, [FromForm] UploadDocumentsRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var docs = await _submissionService.UploadDocumentsAsync(
                    transactionNumber,
                    request.Files.Select(x => (IUploadedFile)new FormFileAdapter(x)).ToList(),
                    cancellationToken);

                return Ok(docs.Select(x => new DocumentListItem(x.Id, x.Title, x.SizeBytes, x.UploadedAt)).ToList());
            }
            catch (NotFoundServiceException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ValidationServiceException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{transactionNumber}/submit")]
        public async Task<ActionResult> Submit([FromRoute] string transactionNumber, [FromBody] SubmitRequest? request, CancellationToken cancellationToken)
        {
            try
            {
                await _submissionService.SubmitAsync(transactionNumber, request?.Email, cancellationToken);
                return Ok();
            }
            catch (NotFoundServiceException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ValidationServiceException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ConfigurationServiceException ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("lookup")]
        public async Task<ActionResult<LookupResponse>> Lookup([FromQuery] string email, [FromQuery] string transactionNumber, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _submissionService.LookupAsync(email, transactionNumber, cancellationToken);
                var docs = result.Documents.Select(x => new DocumentListItem(x.Id, x.Title, x.SizeBytes, x.UploadedAt)).ToList();
                return Ok(new LookupResponse(result.FullName, result.Email, result.TransactionNumber, result.IsSubmitted, result.SubmittedAt, docs));
            }
            catch (NotFoundServiceException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ValidationServiceException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{transactionNumber}/documents/{documentId:guid}")]
        public async Task<IActionResult> ViewDocument([FromRoute] string transactionNumber, [FromRoute] Guid documentId, [FromQuery] string email, CancellationToken cancellationToken)
        {
            try
            {
                var download = await _submissionService.GetDocumentAsync(transactionNumber, documentId, email, cancellationToken);
                return File(download.Content, download.ContentType, download.FileName, enableRangeProcessing: true);
            }
            catch (NotFoundServiceException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ValidationServiceException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public record StartSubmissionRequest(string FullName, string Email);
        public record StartSubmissionResponse(string TransactionNumber);
        public record SubmitRequest(string? Email);

        public class UploadDocumentsRequest
        {
            public required List<IFormFile> Files { get; set; }
        }

        public record DocumentListItem(Guid Id, string Title, long SizeBytes, DateTime UploadedAt);
        public record LookupResponse(string FullName, string Email, string TransactionNumber, bool IsSubmitted, DateTime? SubmittedAt, IReadOnlyList<DocumentListItem> Documents);

        private sealed class FormFileAdapter : IUploadedFile
        {
            private readonly IFormFile _file;

            public FormFileAdapter(IFormFile file)
            {
                _file = file;
            }

            public string FileName => _file.FileName;
            public string? ContentType => _file.ContentType;
            public long Length => _file.Length;
            public Stream OpenReadStream() => _file.OpenReadStream();
        }
    }
}
