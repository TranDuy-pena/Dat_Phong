using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models.ViewModels
{
    public class HomeSearchVM
    {
        [Required]
        [DataType(DataType.Date)]
        public DateTime? Date { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan? StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan? EndTime { get; set; }

        [Range(1, 200)]
        public int? MinCapacity { get; set; }

        [Display(Name = "Thiết bị (csv)")]
        public string? EquipmentsCsv { get; set; }
    }
}
