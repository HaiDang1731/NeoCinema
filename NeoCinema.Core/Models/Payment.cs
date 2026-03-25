using System;
using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }
        public Booking Booking { get; set; } = null!;

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public string Method { get; set; } = "Cash";

        [Required]
        public string Status { get; set; } = "Pending";

        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    }
}
