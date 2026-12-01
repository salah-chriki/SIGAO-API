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
        public DbSet<Dao> Daos { get; set; }
        public DbSet<Lot> Lots { get; set; }
        public DbSet<Bid> Bids { get; set; }
        public DbSet<Revision> Revisions { get; set; }
        public DbSet<Market> Markets { get; set; }
        public DbSet<ProjectHistory> ProjectHistories { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<DocumentConsultation> DocumentConsultations { get; set; }
        public DbSet<DocumentVersion> DocumentVersions { get; set; }
        public DbSet<DocumentReview> DocumentReviews { get; set; }
        public DbSet<ReviewFinding> ReviewFindings { get; set; }
        public DbSet<DossierArchive> DossierArchives { get; set; }
        public DbSet<UserProjectAccess> UserProjectAccess { get; set; }
        public DbSet<UserPermission> UserPermissions { get; set; }
        public DbSet<StageTransition> StageTransitions { get; set; }
        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<StageThreshold> StageThresholds { get; set; }
        public DbSet<FeedbackSubmission> FeedbackSubmissions { get; set; }
        public DbSet<FeedbackAnswer> FeedbackAnswers { get; set; }
        public DbSet<FeedbackItem> FeedbackItems { get; set; }
        public DbSet<FeedbackAttachment> FeedbackAttachments { get; set; }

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
                    .HasMaxLength(50);
            });

            // Configure Division entity
            modelBuilder.Entity<Division>(entity =>
            {
                entity.Property(d => d.Name)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(d => d.Abbreviation)
                    .IsRequired()
                    .HasMaxLength(50);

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

                entity.Property(u => u.Email)
                      .IsRequired()
                      .HasMaxLength(255);
            });

            // Configure ProjectMaster entity
            modelBuilder.Entity<ProjectMaster>(entity =>
            {
                entity.Property(pm => pm.Identifier)
                      .IsRequired()
                      .HasMaxLength(50);

                // The project-master lists read every row newest first (ProjectMasterRepository). Covering, so the
                // read comes out in order without key lookups and without a sort: the sorts of these wide rows
                // (five nvarchar(max) columns) were sized at 20-29 KB a row, 93-503 MB grants for < 7 MB used
                // (SIGAO-API perf/round-2, D4). The table is small (~3 MB); the index is a second copy of it.
                entity.HasIndex(pm => pm.CreatedAt)
                      .IsDescending()
                      .IncludeProperties(pm => new
                      {
                          pm.Identifier,
                          pm.Title,
                          pm.Description,
                          pm.DivisionId,
                          pm.Priority,
                          pm.ExpectedLaunchDate,
                          pm.Nature,
                          pm.PassationMode,
                          pm.IsPpm,
                          pm.UpdatedAt,
                      })
                      .HasDatabaseName("IX_ProjectMasters_CreatedAt");
            });

            // Configure Dao as standalone entity (one-to-one with Project)
            modelBuilder.Entity<Dao>(entity =>
            {
                // Indexable, for the unique reference index (audit R17); a reference is a short "05/2025"
                entity.Property(d => d.Reference).HasMaxLength(450);

                // One-to-one with Project - FK on Dao side
                entity.HasOne(d => d.Project)
                      .WithOne(p => p.Dao)
                      .HasForeignKey<Dao>(d => d.ProjectId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Dao has many Lots
                entity.HasMany(d => d.Lots)
                      .WithOne(l => l.Dao)
                      .HasForeignKey(l => l.DaoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure Revision as polymorphic entity (like Document)
            modelBuilder.Entity<Revision>(entity =>
            {
                entity.Property(r => r.ReviewableId)
                      .IsRequired()
                      .HasMaxLength(450);

                entity.Property(r => r.ReviewableType)
                      .IsRequired()
                      .HasMaxLength(100);

                // Index for efficient querying by parent
                entity.HasIndex(r => new { r.ReviewableType, r.ReviewableId });
            });

            // Configure Lot as standalone entity
            modelBuilder.Entity<Lot>(entity =>
            {
                entity.Property(l => l.EstimatedBudget).HasColumnType("decimal(18,4)");

                // Lot has many Bids
                entity.HasMany(l => l.Bids)
                      .WithOne(b => b.Lot)
                      .HasForeignKey(b => b.LotId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure Bid as standalone entity
            modelBuilder.Entity<Bid>(entity =>
            {
                entity.Property(b => b.Amount).HasColumnType("decimal(18,4)");
            });

            // Configure UserProjectAccess relationship
            modelBuilder.Entity<UserProjectAccess>(entity =>
            {
                entity.HasOne(pa => pa.User)
                      .WithMany(u => u.ProjectAccesses)
                      .HasForeignKey(pa => pa.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Market entity
            modelBuilder.Entity<Market>(entity =>
            {
                entity.Property(m => m.Reference).HasMaxLength(450);

                entity.HasMany(m => m.Lots)
                      .WithOne(l => l.Market)  // Specify navigation property
                      .HasForeignKey(l => l.MarketId)
                      .OnDelete(DeleteBehavior.Restrict);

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

                // a withdrawn document is out of the dossier for every ordinary query; the archive and the project
                // deletion use IgnoreQueryFilters()
                entity.HasQueryFilter(d => d.WithdrawnAt == null);

                // Configure ownership relationship
                entity.Property(d => d.UploadedBy)
                      .HasMaxLength(450);

                // Configure foreign key relationship to User
                entity.HasOne(d => d.UploadedByUser)
                      .WithMany()
                      .HasForeignKey(d => d.UploadedBy)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.Property(d => d.FileVersion).HasDefaultValue(1);
            });

            // The notification bell and my-notifications read a user's notifications as narrow rows (project, read flag,
            // date) before filtering them by access: index-only, instead of a key lookup per row (27,000 for a busy
            // reviewer) (SIGAO-API perf/round-4). Also serves the UserId foreign key, replacing IX_Notifications_UserId.
            modelBuilder.Entity<Notification>()
                .HasIndex(n => new { n.UserId, n.CreatedAt })
                .IsDescending(false, true)
                .IncludeProperties(n => new { n.ProjectId, n.IsRead })
                .HasDatabaseName("IX_Notifications_UserId_CreatedAt");

            // GET /projects/recent-history reads the newest entries (ORDER BY CreatedAt DESC, TOP n). Without this index
            // SQL Server joined and sorted every row with its full user and project to keep 5-25 of them: ~145 ms and
            // an 873 MB memory grant per call (SIGAO-API perf/round-2, D3). Additive: no query changes.
            modelBuilder.Entity<ProjectHistory>()
                .HasIndex(h => h.CreatedAt)
                .IsDescending()
                .HasDatabaseName("IX_ProjectHistories_CreatedAt");

            // The dossier's journey (business-alignment plan, phase 1): read per dossier in order, and per dossier for the
            // latest move into its current stage (the lists' "arrivé le")
            modelBuilder.Entity<StageTransition>(entity =>
            {
                entity.Property(t => t.FromStage).HasMaxLength(40);
                entity.Property(t => t.ToStage).IsRequired().HasMaxLength(40);
                entity.Property(t => t.ActorRole).HasMaxLength(40);
                entity.Property(t => t.Kind).IsRequired().HasMaxLength(20);
                entity.Property(t => t.HistoryEntryId).HasMaxLength(450);
                entity.HasOne(t => t.Project).WithMany().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(t => t.Actor).WithMany().HasForeignKey(t => t.ActorId).OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(t => new { t.ProjectId, t.At }).HasDatabaseName("IX_StageTransitions_Project_At");
            });

            // The working-day calendar and the per-stage wait thresholds (phase 3)
            modelBuilder.Entity<Holiday>(entity =>
            {
                entity.Property(h => h.Label).IsRequired().HasMaxLength(120);
                entity.Property(h => h.Kind).IsRequired().HasMaxLength(20).HasDefaultValue(HolidayKinds.Other);
                entity.Property(h => h.Status).IsRequired().HasMaxLength(20).HasDefaultValue(HolidayStatuses.Confirmed);
                entity.Property(h => h.Source).HasMaxLength(300);
                entity.Property(h => h.GroupKey).HasMaxLength(60);
                entity.Property(h => h.DayIndex).HasDefaultValue(1);
                entity.HasIndex(h => h.GroupKey).HasDatabaseName("IX_Holidays_GroupKey");
                entity.HasIndex(h => h.Date).IsUnique().HasDatabaseName("IX_Holidays_Date");
            });
            modelBuilder.Entity<StageThreshold>(entity =>
            {
                entity.Property(s => s.Stage).IsRequired().HasMaxLength(40);
                entity.HasIndex(s => s.Stage).IsUnique().HasDatabaseName("IX_StageThresholds_Stage");
            });

            // The user consultation (« Consultation SIGAO »): feedback only, read by nothing in the workflow
            modelBuilder.Entity<FeedbackSubmission>(entity =>
            {
                entity.Property(s => s.Number).UseIdentityColumn();
                entity.Property(s => s.Number).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
                entity.Property(s => s.SubmissionKey).IsRequired().HasMaxLength(36);
                entity.Property(s => s.UserId).IsRequired().HasMaxLength(450);
                entity.Property(s => s.UserName).IsRequired().HasMaxLength(200);
                entity.Property(s => s.UserEmail).HasMaxLength(256);
                entity.Property(s => s.UserRole).HasMaxLength(40);
                entity.Property(s => s.DirectionName).HasMaxLength(200);
                entity.Property(s => s.Service).IsRequired().HasMaxLength(20);
                entity.Property(s => s.ServiceOther).HasMaxLength(120);
                entity.Property(s => s.Function).IsRequired().HasMaxLength(120);
                entity.Property(s => s.FinalComment).HasMaxLength(4000);
                entity.Ignore(s => s.Reference);
                entity.HasIndex(s => s.SubmissionKey).IsUnique().HasDatabaseName("IX_FeedbackSubmissions_SubmissionKey");
                entity.HasIndex(s => s.Number).IsUnique().HasDatabaseName("IX_FeedbackSubmissions_Number");
                entity.HasIndex(s => new { s.UserId, s.SubmittedAt }).HasDatabaseName("IX_FeedbackSubmissions_User_SubmittedAt");
                entity.HasIndex(s => new { s.Service, s.SubmittedAt }).HasDatabaseName("IX_FeedbackSubmissions_Service_SubmittedAt");
            });
            modelBuilder.Entity<FeedbackAnswer>(entity =>
            {
                entity.Property(a => a.QuestionKey).IsRequired().HasMaxLength(80);
                entity.Property(a => a.Value).IsRequired().HasMaxLength(4000);
                entity.HasOne(a => a.Submission).WithMany(s => s.Answers).HasForeignKey(a => a.SubmissionId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(a => new { a.QuestionKey, a.SubmissionId }).HasDatabaseName("IX_FeedbackAnswers_Question_Submission");
            });
            modelBuilder.Entity<FeedbackItem>(entity =>
            {
                entity.Property(i => i.Step).IsRequired().HasMaxLength(40);
                entity.Property(i => i.Theme).IsRequired().HasMaxLength(40);
                entity.Property(i => i.Title).IsRequired().HasMaxLength(150);
                entity.Property(i => i.CurrentSituation).IsRequired().HasMaxLength(2000);
                entity.Property(i => i.ExpectedBehaviour).IsRequired().HasMaxLength(2000);
                entity.Property(i => i.Stage).IsRequired().HasMaxLength(40);
                entity.Property(i => i.Impact).IsRequired().HasMaxLength(40);
                entity.Property(i => i.ImpactDetail).HasMaxLength(1000);
                entity.Property(i => i.Example).HasMaxLength(1000);
                entity.Property(i => i.Priority).IsRequired().HasMaxLength(20);
                entity.Property(i => i.Status).IsRequired().HasMaxLength(20);
                entity.Property(i => i.ReviewPriority).HasMaxLength(20);
                entity.Property(i => i.ReviewTheme).HasMaxLength(40);
                entity.Property(i => i.ReviewStage).HasMaxLength(40);
                entity.Property(i => i.DuplicateOfId).HasMaxLength(450);
                entity.Property(i => i.ReviewNote).HasMaxLength(2000);
                entity.Property(i => i.PublicNote).HasMaxLength(1000);
                entity.Property(i => i.RequirementRef).HasMaxLength(40);
                entity.Property(i => i.ReviewedById).HasMaxLength(450);
                entity.Property(i => i.ReviewedByName).HasMaxLength(200);
                entity.HasOne(i => i.Submission).WithMany(s => s.Items).HasForeignKey(i => i.SubmissionId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(i => new { i.SubmissionId, i.Position }).IsUnique().HasDatabaseName("IX_FeedbackItems_Submission_Position");
                entity.HasIndex(i => i.Status).HasDatabaseName("IX_FeedbackItems_Status");
                entity.HasIndex(i => i.Theme).HasDatabaseName("IX_FeedbackItems_Theme");
            });
            modelBuilder.Entity<FeedbackAttachment>(entity =>
            {
                entity.Property(a => a.FileName).IsRequired().HasMaxLength(260);
                entity.Property(a => a.StoredPath).IsRequired().HasMaxLength(500);
                entity.Property(a => a.ContentType).IsRequired().HasMaxLength(100);
                entity.HasOne(a => a.Item).WithMany(i => i.Attachments).HasForeignKey(a => a.ItemId).OnDelete(DeleteBehavior.Cascade);
            });

            // Every file a document has had (document versions, step 2): append-only, one row per number
            modelBuilder.Entity<DocumentVersion>(entity =>
            {
                entity.HasOne<Document>()
                      .WithMany()
                      .HasForeignKey(v => v.DocumentId)
                      .OnDelete(DeleteBehavior.Cascade); // only a project deletion (data correction) removes documents
                entity.HasIndex(v => new { v.DocumentId, v.Number })
                      .IsUnique()
                      .HasDatabaseName("IX_DocumentVersions_Document_Number");
            });

            // Decisions on a version at a review stage, and the points they raise (document versions, step 3). No
            // foreign key to Documents: a withdrawn document keeps its decisions, and a project deletion removes them
            // explicitly (ProjectService.DeleteAsync).
            modelBuilder.Entity<DocumentReview>(entity =>
            {
                entity.HasIndex(r => new { r.DocumentId, r.VersionNumber, r.Stage }).HasDatabaseName("IX_DocumentReviews_Document_Version_Stage");
                entity.HasIndex(r => r.ProjectId).HasDatabaseName("IX_DocumentReviews_ProjectId");
                entity.HasMany(r => r.Findings).WithOne(f => f.Review).HasForeignKey(f => f.ReviewId).OnDelete(DeleteBehavior.Cascade);
            });
            // One archive record per dossier, written when contractualisation ends (step 4)
            modelBuilder.Entity<DossierArchive>(entity =>
            {
                entity.HasIndex(a => a.ProjectId).IsUnique().HasDatabaseName("IX_DossierArchives_ProjectId");
            });
            modelBuilder.Entity<ReviewFinding>(entity =>
            {
                entity.HasIndex(f => f.ProjectId).HasDatabaseName("IX_ReviewFindings_ProjectId");
                entity.HasIndex(f => f.DocumentId).HasDatabaseName("IX_ReviewFindings_DocumentId");
            });

            // Who read which version of a document, at which stage (ux-audit phase 3, decision 5)
            modelBuilder.Entity<DocumentConsultation>(entity =>
            {
                entity.HasOne<Document>()
                      .WithMany()
                      .HasForeignKey(c => c.DocumentId)
                      .OnDelete(DeleteBehavior.Cascade);
                // one record per reader, file version and stage: reading again keeps the first time
                entity.HasIndex(c => new { c.DocumentId, c.FileVersion, c.UserId, c.Stage })
                      .IsUnique()
                      .HasDatabaseName("IX_DocumentConsultations_Document_Version_User_Stage");
            });

            // Configure UserPermission entity
            modelBuilder.Entity<UserPermission>(entity =>
            {
                entity.Property(up => up.Permission)
                      .IsRequired()
                      .HasMaxLength(100);

                entity.HasOne(up => up.User)
                      .WithMany(u => u.Permissions)
                      .HasForeignKey(up => up.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Ensure unique permission per user
                entity.HasIndex(up => new { up.UserId, up.Permission })
                      .IsUnique();
            });

        }
    }
}

