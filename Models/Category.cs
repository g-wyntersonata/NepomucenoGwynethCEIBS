using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        // One category has many equipments.
        public List<Equipment> Equipments { get; set; } = new();
    }
}
