using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Laboratory;
using Equipmentnamespace;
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
    }
}
