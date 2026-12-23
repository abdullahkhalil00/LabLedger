
using System.ComponentModel.DataAnnotations;

namespace Equipmentnamespace
{
    public class EquipmentCatalog
    {
        public int Id { get; set; }

        
        public string? Category { get; set; }

        
        public string? EquipmentName { get; set; }

        
        public string? Condition { get; set; }

       
        public string? Description { get; set; }

        
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        public int? LaboratoryId { get; set; }

        public string? labname { get; set; }
    }
}