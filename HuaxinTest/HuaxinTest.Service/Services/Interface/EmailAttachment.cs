namespace Lafarge.TemplateService.Business.Services.Interface
{
    public record EmailAttachment(string FileName, string ContentType, byte[] Content);
}
