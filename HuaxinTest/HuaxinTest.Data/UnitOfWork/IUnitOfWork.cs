using Lafarge.TemplateService.Data.Repository;

namespace Lafarge.TemplateService.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IRepository<T> Repository<T>() where T : class;
        Task<bool> Complete(CancellationToken cancellationToken = default(CancellationToken));
        //Task<bool> SaveWithAudit(string ClientId = null, string completedBy = null, CancellationToken cancellationToken = default);
        Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null);
        Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null);
    }
}
