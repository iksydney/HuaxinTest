using Lafarge.TemplateService.Business.Services.Interface;

namespace Lafarge.TemplateService.Business.Services.Implementation
{
    public class FileSystemFileStorage : IFileStorage
    {
        private readonly IStoragePathProvider _pathProvider;

        public FileSystemFileStorage(IStoragePathProvider pathProvider)
        {
            _pathProvider = pathProvider;
        }

        public async Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
        {
            var fullPath = GetFullPath(relativePath);
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            await using var stream = File.Create(fullPath);
            await content.CopyToAsync(stream, cancellationToken);
        }

        public Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var fullPath = GetFullPath(relativePath);
            return File.ReadAllBytesAsync(fullPath, cancellationToken);
        }

        public Stream OpenRead(string relativePath)
        {
            var fullPath = GetFullPath(relativePath);
            return File.OpenRead(fullPath);
        }

        public bool Exists(string relativePath)
        {
            var fullPath = GetFullPath(relativePath);
            return File.Exists(fullPath);
        }

        private string GetFullPath(string relativePath)
        {
            var root = _pathProvider.GetRootPath();
            return Path.Combine(root, relativePath);
        }
    }
}

