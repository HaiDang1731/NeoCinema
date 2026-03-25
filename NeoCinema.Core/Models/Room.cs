using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class Room
    {
        [Key]
        public int Id { get; set; }// ID phòng chiếu

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;// Tên phòng chiếu

        [Range(1, 1000)]
        public int Capacity { get; set; }// Sức chứa tối đa

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; } = true;

        // FK tới Cinema
        [Required]
        public int CinemaId { get; set; }// ID rạp chiếu
        public Cinema? Cinema { get; set; }// tham chiếu đến Cinema

        // Navigation
        public ICollection<Seat> Seats { get; set; } = new List<Seat>();// Danh sách các ghế trong phòng
        public ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();// Danh sách các suất chiếu trong phòng
    }
}
