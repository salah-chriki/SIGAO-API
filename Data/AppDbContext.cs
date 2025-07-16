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
            // Owned types for Project
            modelBuilder.Entity<Project>().OwnsMany(p => p.Daos, dao =>
            {
                dao.Property(d => d.EstimatedBudget)
                    .HasColumnType("decimal(18,4)");
                dao.OwnsMany(d => d.Documents);
            });
            modelBuilder.Entity<Project>().OwnsOne(p => p.Contract);
            modelBuilder.Entity<Project>().OwnsOne(p => p.Execution, exec =>
            {
                exec.OwnsOne(e => e.ReceptionCommission);
                exec.OwnsOne(e => e.ReceptionReport);
                exec.OwnsOne(e => e.Invoice);
            });
            modelBuilder.Entity<Project>().OwnsOne(p => p.Payment);

            // Relationships
            modelBuilder.Entity<Direction>()
                .HasMany(d => d.Divisions)
                .WithOne(div => div.Direction)
                .HasForeignKey(div => div.DirectionId);

            modelBuilder.Entity<Direction>()
                .HasMany(d => d.Users)
                .WithOne(u => u.Direction)
                .HasForeignKey(u => u.DirectionId);

            modelBuilder.Entity<Division>()
                .HasMany(div => div.Users)
                .WithOne(u => u.Division)
                .HasForeignKey(u => u.DivisionId);

            modelBuilder.Entity<ProjectMaster>()
                .HasMany(pm => pm.Projects)
                .WithOne(p => p.ProjectMaster)
                .HasForeignKey(p => p.ProjectMasterId);

            modelBuilder.Entity<Project>()
                .HasMany(p => p.Bids)
                .WithOne(b => b.Project)
                .HasForeignKey(b => b.ProjectId);

            modelBuilder.Entity<Project>()
                .HasMany(p => p.History)
                .WithOne(h => h.Project)
                .HasForeignKey(h => h.ProjectId);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Project)
                .WithMany()
                .HasForeignKey(n => n.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Bid>()
                .Property(b => b.Amount)
                .HasColumnType("decimal(18,4)");
        }
    }
} 