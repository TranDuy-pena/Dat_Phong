    using System.ComponentModel.DataAnnotations;

    namespace WebApplication4.Models
    {
        public class Room

        {
            public int Id { get; set; }

            [Required]
            [StringLength(100)]
            public string? Name { get; set; }

            [StringLength(500)]
            public string? Description { get; set; }

            [Required]
            public int Capacity { get; set; }

            [Required]
            [Range(0, double.MaxValue)]
            public decimal PricePerHour { get; set; }

            public string? Location { get; set; }
            public string? ImageUrl { get; set; }
            public bool IsAvailable { get; set; } = true;
            public DateTime CreatedAt { get; set; } = DateTime.Now;
            public DateTime? UpdatedAt { get; set; }

            // Navigation properties
            public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
            public virtual ICollection<RoomFeatureMap> RoomFeatures { get; set; } = new List<RoomFeatureMap>();
            public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();

        }
    }