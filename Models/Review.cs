using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        public string? UserId { get; set; }

        [Required]
        public int RoomId { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsApproved { get; set; } = false;

        // Navigation properties
        public virtual User? User { get; set; }
        public virtual Room? Room { get; set; }
    }
}