using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string? Name { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public int RoomId { get; set; }

        public string? SerialNumber { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime? LastMaintenance { get; set; }
        public bool IsOperational { get; set; } = true;
        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Available";

        // Navigation properties
        public virtual Room? Room { get; set; }
        public virtual ICollection<EquipmentLog>? EquipmentLogs { get; set; }
    }
}