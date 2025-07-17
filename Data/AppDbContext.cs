using Microsoft.EntityFrameworkCore;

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
        public DbSet<Bid> Bids { get; set; }
        public DbSet<ProjectHistory> ProjectHistories { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Relationships
            // Direction 1 - * Division
            modelBuilder.Entity<Division>()
                .HasOne(d => d.Direction)
                .WithMany(dir => dir.Divisions)
                .HasForeignKey(d => d.DirectionId);

            // Direction 1 - * User
            modelBuilder.Entity<User>()
                .HasOne(u => u.Direction)
                .WithMany(dir => dir.Users)
                .HasForeignKey(u => u.DirectionId);

            // Division 1 - * User
            modelBuilder.Entity<User>()
                .HasOne(u => u.Division)
                .WithMany(div => div.Users)
                .HasForeignKey(u => u.DivisionId);

            // Direction 1 - * ProjectMaster
            modelBuilder.Entity<ProjectMaster>()
                .HasOne(pm => pm.Direction)
                .WithMany()
                .HasForeignKey(pm => pm.DirectionId);

            // Division 1 - * ProjectMaster
            modelBuilder.Entity<ProjectMaster>()
                .HasOne(pm => pm.Division)
                .WithMany()
                .HasForeignKey(pm => pm.DivisionId);

            // ProjectMaster 1 - * Project
            modelBuilder.Entity<Project>()
                .HasOne(p => p.ProjectMaster)
                .WithMany(pm => pm.Projects)
                .HasForeignKey(p => p.ProjectMasterId);

            // Project 1 - * Bid
            modelBuilder.Entity<Bid>()
                .HasOne(b => b.Project)
                .WithMany(p => p.Bids)
                .HasForeignKey(b => b.ProjectId);

            // Project 1 - * ProjectHistory
            modelBuilder.Entity<ProjectHistory>()
                .HasOne(ph => ph.Project)
                .WithMany(p => p.History)
                .HasForeignKey(ph => ph.ProjectId);

            // User 1 - * Project (Initiator)
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Initiator)
                .WithMany()
                .HasForeignKey(p => p.InitiatorId);

            // Dao 1 - * Revision
            modelBuilder.Entity<Revision>()
                .HasOne(r => r.Dao)
                .WithMany(d => d.Revisions)
                .HasForeignKey(r => r.DaoId);

            // Project - Dao (1:1 or 0:1)
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Dao)
                .WithOne()
                .HasForeignKey<Project>(p => p.DaoId);

            // Project 1 - 1 Contract
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Contract)
                .WithOne(c => c.Project)
                .HasForeignKey<Contract>(c => c.ProjectId);

            // Dao property configuration
            modelBuilder.Entity<Dao>()
                .Property(b => b.EstimatedBudget)
                .HasColumnType("decimal(18,4)");
            // Bid property configuration
            modelBuilder.Entity<Bid>()
                .Property(b => b.Amount)
                .HasColumnType("decimal(18,4)");
        }
    }
} 