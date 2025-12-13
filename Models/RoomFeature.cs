using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class RoomFeature
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string? Name { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }
        public string? IconClass { get; set; }

        // Navigation properties
        public virtual ICollection<RoomFeatureMap>? RoomFeatures { get; set; } 
    }
}