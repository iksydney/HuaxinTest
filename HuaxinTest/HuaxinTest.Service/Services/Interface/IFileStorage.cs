namespace Lafarge.TemplateService.Business.Services.Interface
{
    public interface IFileStorage
    {
        Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default);
        Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default);
        Stream OpenRead(string relativePath);
        bool Exists(string relativePath);
    }
}

