using Microsoft.EntityFrameworkCore;
using NeoCinema.Core.Models;

namespace NeoCinema.Data.Services
{
    public interface ICinemaService
    {
        Task<Result> DeleteCinemaAsync(int cinemaId, CancellationToken cancellationToken = default);
    }

    public class CinemaService : ICinemaService
    {
        private readonly NeoCinemaDBContext _context;

        public CinemaService(NeoCinemaDBContext context)
        {
            _context = context;
        }

        public async Task<Result> DeleteCinemaAsync(int cinemaId, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var cinema = await _context.Cinemas
                .Include(c => c.Rooms)
                    .ThenInclude(r => r.Showtimes)
                .FirstOrDefaultAsync(c => c.Id == cinemaId, cancellationToken);

            if (cinema == null)
            {
                return Result.NotFound();
            }

            // Không cho xóa nếu còn lịch chiếu trong tương lai
            var hasFutureShowtime = cinema.Rooms.Any(r => r.Showtimes.Any(s => s.StartTime > DateTime.Now));
            if (hasFutureShowtime)
            {
                return Result.Failure("Không thể xóa rạp còn lịch chiếu trong tương lai");
            }

            // Xóa showtimes trước
            var roomIds = cinema.Rooms.Select(r => r.Id).ToList();
            var showtimes = _context.Showtimes.Where(s => roomIds.Contains(s.RoomId));
            _context.Showtimes.RemoveRange(showtimes);

            // Xóa các phòng (Seats sẽ tự cascade)
            _context.Rooms.RemoveRange(cinema.Rooms);

            // Xóa rạp
            _context.Cinemas.Remove(cinema);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result.Success();
        }
    }
}


