using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models.ViewModels

{
    public class BookingViewModel
    {
        public int RoomId { get; set; }
        public string? RoomName { get; set; }

        [Required]
        [Display(Name = "Start Time")]
        public DateTime StartTime { get; set; }

        [Required]
        [Display(Name = "End Time")]
        public DateTime EndTime { get; set; }

        [Required]
        [Range(1, 100, ErrorMessage = "Number of people must be between 1 and 100")]
        [Display(Name = "Number of People")]
        public int NumberOfPeople { get; set; }

        [Display(Name = "Special Requests")]
        [StringLength(500)]
        public string? SpecialRequests { get; set; }

        [Display(Name = "Max People")]
        public int MaxPeople { get; set; }
        public decimal PricePerHour { get; set; }
        public decimal TotalPrice => (decimal)(EndTime - StartTime).TotalHours * PricePerHour;
        public string? PromoCode { get; set; } // 🔹 Mã giảm giá - 4.3 update
    }
}