using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class Ticket
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }
        public Booking Booking { get; set; } = null!;

        [Required]
        public int SeatId { get; set; }
        public Seat Seat { get; set; } = null!;

        [Required]
        public decimal Price { get; set; }
    }
}
