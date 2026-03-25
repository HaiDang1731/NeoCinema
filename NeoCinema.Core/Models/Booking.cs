using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NeoCinema.Core.Enums;

namespace NeoCinema.Core.Models
{
    public class Booking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        [Required]
        public int ShowtimeId { get; set; }
        public Showtime Showtime { get; set; } = null!;

        [Required]
        public decimal TotalAmount { get; set; }


        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        // Quan hệ: 1 booking có nhiều ticket
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

        // Quan hệ: 1 booking có 1 payment
        public Payment? Payment { get; set; }
    }
}
