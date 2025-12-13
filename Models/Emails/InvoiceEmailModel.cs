using System;
using System.Collections.Generic;

namespace WebApplication4.Models.Emails
{
    public sealed class InvoiceEmailItem
    {
        public int Stt { get; init; }
        public string MoTa { get; init; } = "";
        public int SoLuong { get; init; } = 1;      // SL (integer)
        public decimal DonGia { get; init; }        // Đơn giá (cho cả thời lượng)
        public decimal ThanhTien { get; init; }     // Thành tiền
    }

    public sealed class InvoiceEmailModel
    {
        public string RoomName { get; init; } = "";
        public string Building { get; init; } = "";
        public DateTime StartTime { get; init; }
        public DateTime EndTime { get; init; }

        public string CustomerName { get; init; } = "";
        public string CustomerEmail { get; init; } = "";

        public string BookingCode { get; init; } = "";
        public string InvoiceCode { get; init; } = "";     // BK-xx
        public DateTime IssueDate { get; init; }           // ngày lập
        public string StatusText { get; init; } = "Đã thanh toán";

        public decimal Subtotal { get; init; }
        public decimal Discount { get; init; }
        public decimal Total { get; init; }

        public string ManageUrl { get; init; } = "";

        // ✅ Danh sách dòng hóa đơn: 1 dòng “Đặt phòng”, + nhiều dòng “Tiện ích”
        public List<InvoiceEmailItem> Items { get; init; } = new();
    }
}
