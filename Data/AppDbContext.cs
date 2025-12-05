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
        public DbSet<Market> Markets { get; set; }
        public DbSet<Lot> Lots { get; set; }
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
                // EstimatedBudget removed - now computed from Lots

                dao.OwnsMany(d => d.Revisions, rev =>
                {
                    rev.ToTable("DaoRevisions");
                });

                // Note: Lots are now standalone entities, not owned by Dao
                // The relationship is Project -> Dao, and Lot has ProjectId FK
                dao.Ignore(d => d.Lots);
            });

            // Configure Lot as standalone entity (not owned)
            modelBuilder.Entity<Lot>(entity =>
            {
                entity.ToTable("DaoLots");
                entity.HasKey(l => l.Id);
                entity.Property(l => l.EstimatedBudget).HasColumnType("decimal(18,4)");
                
                // Lot has a ProjectId to link back to the Project/Dao
                entity.Property(l => l.ProjectId).IsRequired();

                // Lot owns Bids (one-to-many)
                entity.OwnsMany(l => l.Bids, bid =>
                {
                    bid.ToTable("LotBids");
                    bid.Property(b => b.Amount).HasColumnType("decimal(18,4)");
                });
            });

            // Configure Market entity
            modelBuilder.Entity<Market>(entity =>
            {
                entity.HasMany(m => m.Lots)
                      .WithOne()
                      .HasForeignKey(l => l.MarketId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.OwnsOne(m => m.Contract, contract =>
                {
                    contract.ToTable("MarketContracts");
                });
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