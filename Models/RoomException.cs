namespace WebApplication4.Models
{
    public class RoomException
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public DateTime ExceptionDate { get; set; }
        public string? Reason { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual Room? Room { get; set; }
    }
}