
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Laboratory;
using Equipmentnamespace;
using CategoryModel;
using LabLedger.Models.Workflows;

namespace LabLedger.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<LaboratoryModel> Laboratories { get; set; }

        public DbSet<EquipmentCatalog> EquipmentCatalogs { get; set; }

        public DbSet<Category> Categories { get; set; }
        public DbSet<LabAssistantAssignment> LabAssistantAssignments { get; set; }
        public DbSet<EquipmentReservation> EquipmentReservations { get; set; }
        public DbSet<EquipmentLoan> EquipmentLoans { get; set; }
        public DbSet<MaintenanceRequest> MaintenanceRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EquipmentCatalog>()
                .ToTable("EquipmentCatalog", "dbo");
            modelBuilder.Entity<EquipmentCatalog>()
                .HasOne<Laboratory.LaboratoryModel>()
                .WithMany()
                .HasForeignKey(x => x.LaboratoryId)
                .OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<Category>()
                .ToTable("Categories", "dbo");

            modelBuilder.Entity<LabAssistantAssignment>(entity =>
            {
                entity.ToTable("LabAssistantAssignments", "dbo");
                entity.HasIndex(x => new { x.LabAssistantId, x.LaboratoryId }).IsUnique();
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.LabAssistantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Laboratory.LaboratoryModel>().WithMany().HasForeignKey(x => x.LaboratoryId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<EquipmentReservation>(entity =>
            {
                entity.ToTable("EquipmentReservations", "dbo");
                entity.Property(x => x.ReservationDate).HasColumnType("date");
                entity.Property(x => x.StartTime).HasColumnType("time");
                entity.Property(x => x.EndTime).HasColumnType("time");
                entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByAssistantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<EquipmentCatalog>().WithMany().HasForeignKey(x => x.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Laboratory.LaboratoryModel>().WithMany().HasForeignKey(x => x.LaboratoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<EquipmentLoan>(entity =>
            {
                entity.ToTable("EquipmentLoans", "dbo");
                entity.Property(x => x.IssuedAt).HasColumnType("datetime2");
                entity.Property(x => x.DueAt).HasColumnType("datetime2");
                entity.Property(x => x.ReturnedAt).HasColumnType("datetime2");
                entity.HasIndex(x => x.ReservationId).IsUnique().HasFilter("[ReservationId] IS NOT NULL");
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.IssuedByAssistantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReturnedByAssistantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<EquipmentCatalog>().WithMany().HasForeignKey(x => x.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Laboratory.LaboratoryModel>().WithMany().HasForeignKey(x => x.LaboratoryId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<EquipmentReservation>().WithMany().HasForeignKey(x => x.ReservationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MaintenanceRequest>(entity =>
            {
                entity.ToTable("MaintenanceRequests", "dbo");
                entity.Property(x => x.ReportedAt).HasColumnType("datetime2");
                entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2");
                entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
                entity.Property(x => x.Priority).HasMaxLength(20).IsRequired();
                entity.Property(x => x.DamageType).HasMaxLength(80).IsRequired();
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReportedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByAssistantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<EquipmentCatalog>().WithMany().HasForeignKey(x => x.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Laboratory.LaboratoryModel>().WithMany().HasForeignKey(x => x.LaboratoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
