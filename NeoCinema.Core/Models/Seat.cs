using System.ComponentModel.DataAnnotations;
using NeoCinema.Core.Enums; // để dùng SeatType

namespace NeoCinema.Core.Models
{
    public class Seat
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(10)]
        public string Row { get; set; } = string.Empty; // Ví dụ: A, B, C

        [Required]
        public int Number { get; set; } // Ví dụ: 1,2,3,...

        [Required]
        public SeatType Type { get; set; } = SeatType.Standard; // mặc định ghế thường

        public bool IsAvailable { get; set; } = true;// Ghế có sẵn hay không

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; } = true;

        // FK tới Room
        [Required]
        public int RoomId { get; set; }// ID phòng chiếu
        public Room? Room { get; set; }// tham chiếu đến Room
    }
}
