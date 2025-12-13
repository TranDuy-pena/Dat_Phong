using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class Expense
    {
        public int Id { get; set; }
        [Required] public string Title { get; set; } = default!;
        [Range(0, double.MaxValue)] public decimal Amount { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public string? Note { get; set; }
    }
}
