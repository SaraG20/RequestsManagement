using Microsoft.EntityFrameworkCore;
using RequestsManagement.Core.Entities;

namespace RequestsManagement.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<RequestItem> Requests { get; set; }
        public DbSet<RequestStatusHistory> RequestStatusHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RequestItem>(entity =>
            {
                entity.ToTable("Requests");
                entity.HasKey(r => r.Id);

                entity.Property(r => r.Version)
                    .IsRowVersion()
                    .IsRequired();

                entity.HasIndex(r => new { r.Status, r.Priority, r.CreatedAt })
                    .HasDatabaseName("IX_Requests_Status_Priority_CreatedAt");

                entity.HasIndex(r => new { r.OrganizationName, r.Status })
                    .HasDatabaseName("IX_Requests_OrganizationName_Status");

                entity.HasIndex(r => new { r.AssignedTo })
                    .HasDatabaseName("IX_Requests_AssignedTo");

                entity.HasIndex(r => r.CreatedAt)
                     .HasDatabaseName("IX_Requests_CreatedAt");
            });

            modelBuilder.Entity<RequestStatusHistory>(entity =>
            {
                entity.ToTable("RequestStatusHistories");
                entity.HasKey(h => h.Id);

                entity.HasOne<RequestItem>()
                    .WithMany()
                    .HasForeignKey(h => h.RequestItemId)
                    .OnDelete(DeleteBehavior.Cascade);

                // אינדקס שמונע קריסה כששולפים היסטוריית שינויים (Audit)
                entity.HasIndex(h => h.RequestItemId)
                    .HasDatabaseName("IX_RequestStatusHistories_RequestItemId");

            });
        }

    }
}
