using HuaxinTest.Configuration;
using Lafarge.TemplateService.Business.Services.Interface;
using Microsoft.Extensions.Options;

namespace Lafarge.TemplateService.API.Infrastructure
{
    public class StoragePathProvider : IStoragePathProvider
    {
        private readonly StorageSettings _settings;
        private readonly IWebHostEnvironment _env;

        public StoragePathProvider(IOptions<StorageSettings> settings, IWebHostEnvironment env)
        {
            _settings = settings.Value;
            _env = env;
        }

        public string GetRootPath()
        {
            if (Path.IsPathRooted(_settings.RootPath))
            {
                return _settings.RootPath;
            }

            return Path.Combine(_env.ContentRootPath, _settings.RootPath);
        }
    }
}

