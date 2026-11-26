using DocumentService.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<ApprovalHistory> ApprovalHistories => Set<ApprovalHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Title).IsRequired();
            entity.Property(d => d.Content).IsRequired();
            entity.Property(d => d.CreatedBy).IsRequired();
            entity.Property(d => d.ApproverId).IsRequired();
            entity.Property(d => d.Status).IsRequired();
            entity.Property(d => d.CreatedAt).IsRequired();
            entity.Property(d => d.UpdatedAt).IsRequired();

            entity.HasMany(d => d.ApprovalHistories)
                .WithOne(h => h.Document)
                .HasForeignKey(h => h.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApprovalHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.DocumentId).IsRequired();
            entity.Property(h => h.Action).IsRequired();
            entity.Property(h => h.ActorId).IsRequired();
            entity.Property(h => h.Comment).IsRequired(false);
            entity.Property(h => h.Timestamp).IsRequired();
        });
    }
}
