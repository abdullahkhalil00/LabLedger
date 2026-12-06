
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Laboratory;
using Equipmentnamespace;
using CategoryModel;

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EquipmentCatalog>()
                .ToTable("EquipmentCatalog", "dbo");
            modelBuilder.Entity<Category>()
                .ToTable("Categories", "dbo");
        }
    }
}
