using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NeoCinema.Core.Models
{
    public class Showtime
    {
        [Key]
        public int Id { get; set; }// ID lịch chiếu

        [Required]
        public int MovieId { get; set; }
        public Movie? Movie { get; set; }

        [Required]
        public int RoomId { get; set; }
        public Room? Room { get; set; }

        [Required]
        [Display(Name = "Ngày, thời gian chiếu")]
        public DateTime StartTime { get; set; }

        [Required]
        [Display(Name = "Ngày, thời gian kết thúc chiếu")]
        public DateTime EndTime { get; set; }

        [Required]
        [Display(Name = "Thời hạn bắt đầu chiếu")]
        public DateTime ValidFrom { get; set; }

        [Required]
        [Display(Name = "Thời hạn kết thúc chiếu")]
        public DateTime ValidTo { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Giá vé")]
        public decimal TicketPrice { get; set; }

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; } = true;
    }
}
