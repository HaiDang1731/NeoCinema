using Microsoft.EntityFrameworkCore;
using NeoCinema.Core.Models;
using NeoCinema.Core.Enums; // để dùng MovieStatus, SeatType

namespace NeoCinema.Data
{
    public class NeoCinemaDBContext : DbContext
    {
        public NeoCinemaDBContext(DbContextOptions<NeoCinemaDBContext> options)
            : base(options)
        {
        }

        // DbSet properties để map các model
        public DbSet<Cinema> Cinemas { get; set; }
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Showtime> Showtimes { get; set; }
        
        // User Management
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }

        // Booking Management
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Ticket> Tickets { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // --- Quan hệ ---
            modelBuilder.Entity<Room>()
                .HasOne(r => r.Cinema)
                .WithMany(c => c.Rooms)
                .HasForeignKey(r => r.CinemaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Seat>()
                .HasOne(s => s.Room)
                .WithMany(r => r.Seats)
                .HasForeignKey(s => s.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Showtime>()
                .HasOne(s => s.Movie)
                .WithMany(m => m.Showtimes)
                .HasForeignKey(s => s.MovieId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Showtime>()
                .HasOne(s => s.Room)
                .WithMany(r => r.Showtimes)
                .HasForeignKey(s => s.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Enum Conversion (lưu string thay vì int) ---
            modelBuilder.Entity<Seat>()
                .Property(s => s.Type)
                .HasConversion<string>();

            modelBuilder.Entity<Movie>()
                .Property(m => m.Status)
                .HasConversion<string>();

            // --- Decimal precision ---
            modelBuilder.Entity<Showtime>()
                .Property(s => s.TicketPrice)
                .HasPrecision(18, 2);

            // --- Indexes ---
            modelBuilder.Entity<Showtime>()
                .HasIndex(s => s.StartTime);

            modelBuilder.Entity<Showtime>()
                .HasIndex(s => new { s.MovieId, s.StartTime });

            modelBuilder.Entity<Showtime>()
                .HasIndex(s => new { s.RoomId, s.StartTime });

            modelBuilder.Entity<Showtime>()
                .HasIndex(s => new { s.ValidFrom, s.ValidTo });

            modelBuilder.Entity<Seat>()
                .HasIndex(s => new { s.RoomId, s.Row, s.Number })
                .IsUnique();

            modelBuilder.Entity<Room>()
                .HasIndex(r => new { r.CinemaId, r.Name })
                .IsUnique();

            modelBuilder.Entity<Movie>()
                .HasIndex(m => m.Status);

            modelBuilder.Entity<Movie>()
                .HasIndex(m => new { m.Status, m.ReleaseDate });

            modelBuilder.Entity<Cinema>()
                .HasIndex(c => c.Region);

            modelBuilder.Entity<Cinema>()
                .HasIndex(c => c.IsActive);

            // --- User Management Relationships ---
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);

            // --- User Management Indexes ---
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<Permission>()
                .HasIndex(p => new { p.Controller, p.Action })
                .IsUnique();

            modelBuilder.Entity<UserRole>()
                .HasIndex(ur => new { ur.UserId, ur.RoleId })
                .IsUnique();

            modelBuilder.Entity<RolePermission>()
                .HasIndex(rp => new { rp.RoleId, rp.PermissionId })
                .IsUnique();

            // --- Booking Management Relationships ---
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Showtime)
                .WithMany()
                .HasForeignKey(b => b.ShowtimeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Payment)
                .WithOne(p => p.Booking)
                .HasForeignKey<Payment>(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Booking>()
                .HasMany(b => b.Tickets)
                .WithOne(t => t.Booking)
                .HasForeignKey(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Seat)
                .WithMany()
                .HasForeignKey(t => t.SeatId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Booking Management Enum Conversions ---
            modelBuilder.Entity<Booking>()
                .Property(b => b.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Payment>()
                .Property(p => p.Method)
                .HasConversion<string>();

            modelBuilder.Entity<Payment>()
                .Property(p => p.Status)
                .HasConversion<string>();

            // --- Booking Management Decimal Precision ---
            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Ticket>()
                .Property(t => t.Price)
                .HasPrecision(18, 2);

            // --- Booking Management Indexes ---
            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.UserId);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.ShowtimeId);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.Status);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.CreatedAt);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => new { b.UserId, b.CreatedAt });

            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.BookingId);

            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.Status);

            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.PaidAt);

            modelBuilder.Entity<Ticket>()
                .HasIndex(t => t.BookingId);

            modelBuilder.Entity<Ticket>()
                .HasIndex(t => t.SeatId);

            modelBuilder.Entity<Ticket>()
                .HasIndex(t => new { t.BookingId, t.SeatId })
                .IsUnique();
        }
    }
}
