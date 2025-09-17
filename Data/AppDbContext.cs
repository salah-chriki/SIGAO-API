using Microsoft.EntityFrameworkCore;
using sigao.api.Models;

namespace sigao.api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Direction> Directions { get; set; }
        public DbSet<Division> Divisions { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ProjectMaster> ProjectMasters { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectHistory> ProjectHistories { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<UserProjectAccess> UserProjectAccess { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure Direction entity
            modelBuilder.Entity<Direction>(entity =>
            {
                entity.Property(d => d.Name)
                    .IsRequired()
                    .HasMaxLength(255);
                
                entity.Property(d => d.Abbreviation)
                    .IsRequired()
                    .HasMaxLength(10);
            });

            // Configure Division entity
            modelBuilder.Entity<Division>(entity =>
            {
                entity.Property(d => d.Name)
                    .IsRequired()
                    .HasMaxLength(255);
                
                entity.Property(d => d.Abbreviation)
                    .IsRequired()
                    .HasMaxLength(10);
                
                entity.Property(d => d.DirectionId)
                    .IsRequired(false);
                
                // Configure the relationship with Direction
                entity.HasOne(d => d.Direction)
                    .WithMany(dir => dir.Divisions)
                    .HasForeignKey(d => d.DirectionId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(e => e.PasswordLastChangedAt)
                      .IsRequired(false)
                      .HasColumnType("datetime2");
                
                entity.Property(e => e.ForcePasswordChange)
                      .IsRequired()
                      .HasDefaultValue(false);
                
                entity.Property(e => e.PasswordResetToken)
                      .IsRequired(false);
                
                entity.Property(e => e.PasswordResetTokenExpiry)
                      .IsRequired(false)
                      .HasColumnType("datetime2");
                
                // Configure the relationship with Division
                entity.HasOne(u => u.Division)
                    .WithMany(d => d.Users)
                    .HasForeignKey(u => u.DivisionId)
                    .OnDelete(DeleteBehavior.SetNull);
                
                // Configure optional relationship with Direction
                entity.HasOne(u => u.Direction)
                    .WithMany()
                    .HasForeignKey(u => u.DirectionId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure UserProjectAccess relationship
            modelBuilder.Entity<UserProjectAccess>(entity =>
            {
                entity.HasOne(pa => pa.User)
                      .WithMany(u => u.ProjectAccesses)
                      .HasForeignKey(pa => pa.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Project owns Dao (one-to-one, separate table)
            modelBuilder.Entity<Project>().OwnsOne(p => p.Dao, dao =>
            {
                dao.ToTable("ProjectDaos");
                dao.Property(d => d.EstimatedBudget).HasColumnType("decimal(18,4)");

                dao.OwnsMany(d => d.Revisions, rev =>
                {
                    rev.ToTable("DaoRevisions");
                });
            });

            // Project owns Bids (one-to-many, separate table)
            modelBuilder.Entity<Project>().OwnsMany(p => p.Bids, bid =>
            {
                bid.ToTable("ProjectBids");
                bid.Property(b => b.Amount).HasColumnType("decimal(18,4)");
            });

            // Project owns Contract (one-to-one, separate table)
            modelBuilder.Entity<Project>().OwnsOne(p => p.Contract, contract =>
            {
                contract.ToTable("ProjectContracts");
            });

            // Configure Document as standalone entity
            modelBuilder.Entity<Document>(entity =>
            {
                // Configure required fields with proper constraints
                entity.Property(d => d.Name)
                      .IsRequired()
                      .HasMaxLength(255);

                entity.Property(d => d.Url)
                      .IsRequired()
                      .HasMaxLength(2000);

                entity.Property(d => d.DocumentableId)
                      .IsRequired()
                      .HasMaxLength(450);

                entity.Property(d => d.DocumentableType)
                      .IsRequired()
                      .HasMaxLength(100);

                entity.Property(d => d.Type)
                      .HasMaxLength(255);

                entity.Property(d => d.Size)
                      .IsRequired();

                entity.Property(d => d.Category)
                      .IsRequired();

                // Add composite index for performance on polymorphic queries
                entity.HasIndex(d => new { d.DocumentableId, d.DocumentableType })
                      .HasDatabaseName("IX_Documents_DocumentableId_DocumentableType");

                // Add individual index on DocumentableType for filtering by type
                entity.HasIndex(d => d.DocumentableType)
                      .HasDatabaseName("IX_Documents_DocumentableType");

                // Configure ownership relationship
                entity.Property(d => d.UploadedBy)
                      .HasMaxLength(450);

                // Configure foreign key relationship to User
                entity.HasOne(d => d.UploadedByUser)
                      .WithMany()
                      .HasForeignKey(d => d.UploadedBy)
                      .OnDelete(DeleteBehavior.SetNull);
            });

        }
    }
}