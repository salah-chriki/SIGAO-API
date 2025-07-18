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
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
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

            // Project owns ProjectHistories (one-to-many, separate table)
            modelBuilder.Entity<Project>().OwnsMany(p => p.History, hist =>
            {
                hist.ToTable("ProjectHistories");
            });

            // Project owns Contract (one-to-one, separate table)
            modelBuilder.Entity<Project>().OwnsOne(p => p.Contract, contract =>
            {
                contract.ToTable("ProjectContracts");
            });
        }
    }
} 