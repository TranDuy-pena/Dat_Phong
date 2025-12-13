using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace WebApplication4.ViewModels
{
    public class AddRoomWithEquipmentVM
    {
        public int Id { get; set; }
        // Thông tin phòng
        [Required]
        [StringLength(100)]
        [Display(Name = "Tên Phòng")]
        public string? Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Sức chứa")]
        public int Capacity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Giá theo giờ")]
        public decimal PricePerHour { get; set; }

        [Display(Name = "Địa điểm")]
        public string? Location { get; set; }

        [Display(Name = "Ảnh phòng")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Khả dụng")]
        public bool IsAvailable { get; set; } = true;

        // Danh sách thiết bị (sử dụng EquipmentVM thay vì RoomEquipmentVM)
        public List<EquipmentVM> EquipmentList { get; set; } = new List<EquipmentVM>();

        // Tính năng phòng
        public List<int> SelectedFeatureIds { get; set; } = new List<int>();
    }

    public class EquipmentVM
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Tên thiết bị")]
        public string? Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Display(Name = "Số serial")]
        public string? SerialNumber { get; set; }

        [Display(Name = "Ngày mua")]
        public DateTime PurchaseDate { get; set; } = DateTime.Now;

        [Display(Name = "Hoạt động")]
        public bool IsOperational { get; set; } = true;

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Available";
    }
}