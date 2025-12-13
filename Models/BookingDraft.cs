using System;
using System.Collections.Generic;

namespace WebApplication4.Models
{
    public class BookingDraft
    {
        public int RoomId { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public int NumberOfPeople { get; set; }

        public string? SpecialRequests { get; set; }
        public string? PromoCode { get; set; }

        public Dictionary<string, int> OptionsQty { get; set; } = new();
    }
}
