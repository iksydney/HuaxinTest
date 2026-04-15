using Dapper;
using Lafarge.TemplateService.Data.DataAccess;
using Lafarge.TemplateService.Data.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lafarge.TemplateService.Data.UnitOfWork
{
    public class UnitofWork : IUnitOfWork
    {

        private readonly AppDbContext _context;
        private IDbContextTransaction _transaction;
        private readonly Dictionary<Type, object> _repositories = new Dictionary<Type, object>();

        public Dictionary<Type, object> Repositories
        {
            get => _repositories;
            set => Repositories = value;
        }
        public UnitofWork(AppDbContext context)
        {

            _context = context;
        }

        public async Task<bool> Complete(CancellationToken cancellationToken = default(CancellationToken))
        {

            return await _context.SaveChangesAsync() > 0;
        }

        //public async Task<bool> SaveWithAudit(string InitaitedBy = null, string completedBy = null, CancellationToken cancellationToken = default)
        //{
        //    return await _context.SaveChangesWithAuditAsync(InitaitedBy, completedBy);
        //}
        public IRepository<T> Repository<T>() where T : class
        {
            if (Repositories.Keys.Contains(typeof(T)))
            {
                return Repositories[typeof(T)] as IRepository<T>;
            }

            IRepository<T> repo = new BudgetRepsitory<T>(_context);
            Repositories.Add(typeof(T), repo);
            return repo;
        }

        public void Dispose()
        {
            _context.Dispose();
        }
        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null)
        {
            using (var connection = _context.Database.GetDbConnection())
            {
                await connection.OpenAsync();
                return await connection.QueryAsync<T>(sql, parameters);
            }
        }
        public async Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null)
        {
            using (var connection = _context.Database.GetDbConnection())
            {
                await connection.OpenAsync();
                return await connection.QueryFirstOrDefaultAsync<T>(sql, parameters);
            }
        }
        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }
        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }
    }
}
