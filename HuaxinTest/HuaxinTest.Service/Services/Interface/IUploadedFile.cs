namespace Lafarge.TemplateService.Business.Services.Interface
{
    public interface IUploadedFile
    {
        string FileName { get; }
        string? ContentType { get; }
        long Length { get; }
        Stream OpenReadStream();
    }
}

