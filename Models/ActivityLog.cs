using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace WebApplication4.Models

{
    public class ActivityLog
    {
        public int Id { get; set; }

        // 🔗 Khóa ngoại đến bảng User (Identity)
        [ForeignKey("User")]
        public string? UserId { get; set; }
        public virtual User? User { get; set; }

        public string Action { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
