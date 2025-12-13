using System;

namespace WebApplication4.Models.Emails
{
    public sealed class BookingEmailModel
    {
        public string RoomName { get; init; } = "";
        public string Building { get; init; } = "";
        public DateTime StartTime { get; init; }
        public DateTime EndTime { get; init; }
        public string TimezoneName { get; init; } = "Asia/Ho_Chi_Minh";
        public string BookedByName { get; init; } = "";
        public string BookedByEmail { get; init; } = "";
        public string Code { get; init; } = "";
        public string ManageUrl { get; init; } = "";
    }
}
