using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication4.Models
{
    public class Booking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string? UserId { get; set; }
        public string? OptionsJson { get; set; } // lưu optionsQty dạng JSON

        [Required]
        public int RoomId { get; set; }

        [Required]
        [Display(Name = "Thời gian bắt đầu")]
        public DateTime StartTime { get; set; }

        [Required]
        [Display(Name = "Thời gian kết thúc")]
        public DateTime EndTime { get; set; }

        [Required]
        [Range(1, 100)]
        [Display(Name = "Số người")]
        public int NumberOfPeople { get; set; }

        [Display(Name = "Yêu cầu đặc biệt")]
        public string? SpecialRequests { get; set; }

        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }

        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "Ngày hủy")]
        public DateTime? CancelledAt { get; set; }

        [Display(Name = "Ngày đặt")]
        public DateTime BookingDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Cancelled, Completed

        [Range(0, double.MaxValue)]
        [Display(Name = "Tổng tiền")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }
        // Discount update - 4.3
        [Precision(18, 2)]
        public decimal Subtotal { get; set; } // 🔹 Tổng tiền gốc (chưa giảm)

        [Precision(18, 2)]
        public decimal DiscountAmount { get; set; } // 🔹 Số tiền đã giảm

        [MaxLength(50)]
        public string? PromoCode { get; set; } // 🔹 Mã giảm giá đã áp dụng
        // End Discount update - 4.3

        [Display(Name = "Hạn thanh toán")]
        public DateTime? PaymentDue { get; set; }

        [Display(Name = "Token xác nhận")]
        public string? ConfirmationToken { get; set; }

        [Display(Name = "Thời gian xác nhận")]
        public DateTime? ConfirmedAt { get; set; }

        [Display(Name = "Đã gửi email")]
        public bool IsEmailSent { get; set; } = false;

        [Display(Name = "Đã duyệt")]
        public bool IsApproved { get; set; } = false;

        // === BỔ SUNG THÊM ===

        [Display(Name = "Thời gian check-in thực tế")]
        public DateTime? ActualCheckIn { get; set; }

        [Display(Name = "Thời gian check-out thực tế")]
        public DateTime? ActualCheckOut { get; set; }

        [Display(Name = "Đánh giá")]
        [Range(1, 5)]
        public int? Rating { get; set; }

        [Display(Name = "Nhận xét")]
        public string? Review { get; set; }

        // Navigation properties
        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(RoomId))]
        public virtual Room? Room { get; set; }

        // ✅ Sửa thành collection để 1 booking có thể có nhiều hóa đơn
        public virtual ICollection<Invoice>? Invoices { get; set; } = new List<Invoice>();
    }
}