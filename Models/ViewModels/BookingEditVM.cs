using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models.ViewModels
{
    public class BookingEditVM
    {
        public int Id { get; set; }
        public int RoomId { get; set; }

        public string RoomName { get; set; } = string.Empty;
        public string? RoomLocation { get; set; }
        public int Capacity { get; set; }

        [Display(Name = "Bắt đầu")]
        public DateTime StartTime { get; set; }

        [Display(Name = "Kết thúc")]
        public DateTime EndTime { get; set; }

        [Display(Name = "Số người")]
        public int NumberOfPeople { get; set; }

        public decimal PricePerHour { get; set; }  // giá phòng / giờ
        public decimal CurrentTotal { get; set; }  // tổng hiện tại
        public string? SpecialRequests { get; set; } // đang lưu tiện ích/ghi chú
    }
}
