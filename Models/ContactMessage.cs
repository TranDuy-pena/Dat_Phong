using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication4.Models
{
    public class ContactMessage
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string? Name { get; set; }

        [Required, EmailAddress]
        public string? Email { get; set; }

        [Required, StringLength(200)]
        public string? Subject { get; set; }

        [Required, StringLength(2000)]
        public string? Message { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsRead { get; set; } = false;

        // 🔗 Thêm liên kết đến User
        [ForeignKey("User")]
        public string? UserId { get; set; }   // IdentityUser.Id là kiểu string
        public virtual User? User { get; set; }
    }
}
