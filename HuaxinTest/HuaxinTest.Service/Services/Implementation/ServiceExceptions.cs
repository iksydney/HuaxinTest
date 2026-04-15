namespace Lafarge.TemplateService.Business.Services.Implementation
{
    public abstract class ServiceException : Exception
    {
        protected ServiceException(string message) : base(message)
        {
        }
    }

    public sealed class NotFoundServiceException : ServiceException
    {
        public NotFoundServiceException(string message) : base(message)
        {
        }
    }

    public sealed class ValidationServiceException : ServiceException
    {
        public ValidationServiceException(string message) : base(message)
        {
        }
    }

    public sealed class ConfigurationServiceException : ServiceException
    {
        public ConfigurationServiceException(string message) : base(message)
        {
        }
    }
}
