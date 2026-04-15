using Lafarge.TemplateService.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System;

namespace Lafarge.TemplateService.Data.DataAccess
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Submission> Submissions { get; set; } = null!;
        public DbSet<SubmissionDocument> SubmissionDocuments { get; set; } = null!;
        protected override void OnModelCreating(ModelBuilder build)
        {
            base.OnModelCreating(build);

            build.Entity<Submission>(entity =>
            {
                entity.HasIndex(x => x.TransactionNumber).IsUnique();
                entity.HasIndex(x => new { x.Email, x.TransactionNumber }).IsUnique();
                entity.Property(x => x.Email).HasMaxLength(320);
                entity.Property(x => x.FullName).HasMaxLength(200);
                entity.Property(x => x.TransactionNumber).HasMaxLength(64);
            });

            build.Entity<SubmissionDocument>(entity =>
            {
                entity.Property(x => x.Title).HasMaxLength(260);
                entity.Property(x => x.OriginalFileName).HasMaxLength(260);
                entity.Property(x => x.ContentType).HasMaxLength(200);
                entity.Property(x => x.StoragePath).HasMaxLength(1024);

                entity.HasOne(x => x.Submission)
                    .WithMany(x => x.Documents)
                    .HasForeignKey(x => x.SubmissionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
