namespace WebApplication4.Models
{
    public class EquipmentLog
    {
        public int Id { get; set; }
        public int EquipmentId { get; set; }
        public string? Action { get; set; } // Maintenance, Repair, Replacement
        public string? Description { get; set; }
        public DateTime LogDate { get; set; } = DateTime.Now;
        public string? PerformedBy { get; set; }

        // Navigation properties
        public virtual Equipment? Equipment { get; set; }
    }
}