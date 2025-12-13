using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication4.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Mã hóa đơn")]
        public string Code { get; set; } = default!;

        public int? BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking? Booking { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Số tiền")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [StringLength(20)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue, Cancelled

        [Display(Name = "Ngày phát hành")]
        public DateTime IssueDate { get; set; } = DateTime.Today;

        [Display(Name = "Hạn thanh toán")]
        public DateTime? DueDate { get; set; }

        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }

        // === BỔ SUNG THÊM ===

        [Display(Name = "Phương thức thanh toán")]
        [StringLength(50)]
        public string? PaymentMethod { get; set; } // Cash, BankTransfer, CreditCard, MoMo

        [Display(Name = "Ngày thanh toán")]
        public DateTime? PaidDate { get; set; }

        [Display(Name = "Mã giao dịch")]
        [StringLength(100)]
        public string? TransactionId { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedAt { get; set; }

        // Navigation property cho InvoiceItems (nếu cần chi tiết hóa đơn)
    }
}