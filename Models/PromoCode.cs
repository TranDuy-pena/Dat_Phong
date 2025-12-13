using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class PromoCode
    {
        public int Id { get; set; }
        [Required, StringLength(50)] public string Code { get; set; } = default!;
        [Range(0, 100)] public int DiscountPercent { get; set; } = 10;   // %
        [Range(0, double.MaxValue)] public decimal? MaxDiscount { get; set; }
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(1);
        public bool Active { get; set; } = true;
        public string? Campaign { get; set; }
    }
}
