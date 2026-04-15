using Lafarge.TemplateService.Data.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Lafarge.TemplateService.API.Extensions
{
    public static class MigrationsExtensions
    {
        public static async Task ApplyPendingMigrationsAsync(this WebApplication app, CancellationToken cancellationToken = default)
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        public static void RunMigrations(this IServiceCollection services)
        {
            // Ensure the database is created and all pending migrations are applied
            using (var serviceScope = services.BuildServiceProvider().CreateScope())
            {
                var dbContext = serviceScope.ServiceProvider.GetRequiredService<AppDbContext>();
                var hasMigrations = dbContext.Database.GetMigrations().Any();
                if (hasMigrations)
                {
                    dbContext.Database.Migrate();
                    return;
                }

                dbContext.Database.EnsureCreated();
            }
        }
    }
}
