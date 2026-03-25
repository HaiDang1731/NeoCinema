using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class Cinema
    {
        [Key]
        [Display(Name = "Mã rạp")]
        public int Id { get; set; }

        [Display(Name = "Tên rạp")]
        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Khu vực")]
        [StringLength(100)]
        public string? Region { get; set; }

        [Display(Name = "Địa chỉ")]
        [Required, StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [Display(Name = "Kinh độ")]
        public double? Longitude { get; set; }
        [Display(Name = "Vĩ độ")]
        public double? Latitude { get; set; }

        [Display(Name = "Email")]
        [EmailAddress]
        public string? Email { get; set; }
        [Display(Name = "Số điện thoại")]
        [Phone]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Mô tả")]
        [StringLength(1000)]
        public string? Description { get; set; }

        [Display(Name = "Giờ mở cửa")]
        public TimeSpan? OpenTime { get; set; }
        [Display(Name = "Giờ đóng cửa")]
        public TimeSpan? CloseTime { get; set; }

        [Display(Name = "Sức chứa")]
        [Range(1, 10000)]
        public int? Capacity { get; set; }

        [Display(Name = "Website")]
        [Url]
        public string? Website { get; set; }

        [Display(Name = "Trạng thái hoạt động")]
        public bool IsActive { get; set; } = true;

        // Navigation: 1 rạp có nhiều phòng
        public ICollection<Room> Rooms { get; set; } = new List<Room>();
    }
}
