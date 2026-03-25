using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NeoCinema.Core.Models;
using NeoCinema.Data;
using NeoCinema.Data.Services;
using NeoCinema.Core.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using NeoCinema.Admin.Attributes;

namespace NeoCinema.Admin.Controllers;

[RequireLogin]
public class AdminController : Controller
{
    private readonly ILogger<AdminController> _logger;
    private readonly NeoCinemaDBContext _dbContext;
    private readonly ICinemaService _cinemaService;

    public AdminController(ILogger<AdminController> logger, NeoCinemaDBContext dbContext, ICinemaService cinemaService)
    {
        _logger = logger;
        _dbContext = dbContext;
        _cinemaService = cinemaService;
    }

    private bool IsSuperAdmin()
    {
        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;
        return roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => string.Equals(r, "SuperAdmin", StringComparison.OrdinalIgnoreCase));
    }

    //Quản trị
    public IActionResult Dashboard()
    {
        return View();
    }

    // Cinema Controller
    [HttpGet]
    public async Task<IActionResult> Cinema()
    {
        var cinemas = await _dbContext.Cinemas
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .ToListAsync();
        return View(cinemas);
    }

    [HttpGet]
    public IActionResult CinemaCreate()
    {
        return View("CinemaForm", new Cinema());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CinemaCreate(Cinema model)
    {
        if (!ModelState.IsValid)
        {
            return View("CinemaForm", model);
        }

        _dbContext.Cinemas.Add(model);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Cinema));
    }

    [HttpGet]
    public async Task<IActionResult> CinemaEdit(int id)
    {
        var cinema = await _dbContext.Cinemas.FindAsync(id);
        if (cinema == null)
        {
            return NotFound();
        }

        return View("CinemaForm", cinema);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CinemaEdit(int id, Cinema model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("CinemaForm", model);
        }

        var existing = await _dbContext.Cinemas.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        existing.Name = model.Name;
        existing.Region = model.Region;
        existing.Address = model.Address;
        existing.Longitude = model.Longitude;
        existing.Latitude = model.Latitude;
        existing.Email = model.Email;
        existing.PhoneNumber = model.PhoneNumber;
        existing.Description = model.Description;
        existing.OpenTime = model.OpenTime;
        existing.CloseTime = model.CloseTime;
        existing.Capacity = model.Capacity;
        existing.Website = model.Website;
        existing.IsActive = model.IsActive;

        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Cinema));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CinemaDelete(int id)
    {
        var result = await _cinemaService.DeleteCinemaAsync(id);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Xóa rạp thất bại");
            var cinemas = await _dbContext.Cinemas.AsNoTracking().ToListAsync();
            return View("Cinema", cinemas);
        }

        return RedirectToAction(nameof(Cinema));
    }

    // --------------------- Cinema Details + Rooms/Seats ---------------------
    [HttpGet]
    public async Task<IActionResult> CinemaDetails(int id)
    {
        var cinema = await _dbContext.Cinemas
            .Include(c => c.Rooms)
                .ThenInclude(r => r.Seats)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (cinema == null)
        {
            return NotFound();
        }

        ViewBag.SeatTypes = Enum.GetValues(typeof(SeatType));
        return View(cinema);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomCreate(int cinemaId, [FromForm] Room room, [FromForm] bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(room.Name) || room.Capacity <= 0)
        {
            TempData["Error"] = "Tên phòng và sức chứa phải hợp lệ";
            return RedirectToAction(nameof(CinemaDetails), new { id = cinemaId });
        }

        room.CinemaId = cinemaId;
        room.IsActive = isActive; // Sử dụng giá trị từ form
        _dbContext.Rooms.Add(room);
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã thêm phòng chiếu";
        return RedirectToAction(nameof(CinemaDetails), new { id = cinemaId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatCreate(int roomId, [FromForm] Seat seat)
    {
        var room = await _dbContext.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
        if (room == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(seat.Row) || seat.Number <= 0)
        {
            TempData["Error"] = "Hàng ghế và số ghế phải hợp lệ";
            return RedirectToAction(nameof(CinemaDetails), new { id = room.CinemaId });
        }

        seat.RoomId = roomId;
        seat.IsActive = true; // Đảm bảo IsActive được set
        _dbContext.Seats.Add(seat);
        try
        {
            await _dbContext.SaveChangesAsync();
            TempData["Success"] = "Đã thêm ghế";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Ghế đã tồn tại trong phòng này";
        }

        return RedirectToAction(nameof(RoomDetails), new { id = room.Id });
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatGenerateBulk(
        int roomId,
        [FromForm] string fromRow,
        [FromForm] string toRow,
        [FromForm] int startNumber,
        [FromForm] int seatsPerRow,
        [FromForm] SeatType type)
    {
        var room = await _dbContext.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
        if (room == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(fromRow) || string.IsNullOrWhiteSpace(toRow) || startNumber <= 0 || seatsPerRow <= 0)
        {
            TempData["Error"] = "Thông số tạo ghế không hợp lệ";
            return RedirectToAction(nameof(CinemaDetails), new { id = room.CinemaId });
        }

        char startRowChar = char.ToUpper(fromRow.Trim()[0]);
        char endRowChar = char.ToUpper(toRow.Trim()[0]);
        if (startRowChar < 'A' || endRowChar > 'Z' || startRowChar > endRowChar)
        {
            TempData["Error"] = "Khoảng hàng ghế không hợp lệ (A-Z)";
            return RedirectToAction(nameof(CinemaDetails), new { id = room.CinemaId });
        }

        var existing = await _dbContext.Seats
            .Where(s => s.RoomId == roomId)
            .Select(s => new { s.Row, s.Number })
            .ToListAsync();
        var existingSet = new HashSet<string>(existing.Select(e => $"{e.Row}:{e.Number}"));

        var newSeats = new List<Seat>();
        int created = 0, skipped = 0;
        for (char r = startRowChar; r <= endRowChar; r++)
        {
            for (int n = startNumber; n < startNumber + seatsPerRow; n++)
            {
                string key = $"{r}:{n}";
                if (existingSet.Contains(key))
                {
                    skipped++;
                    continue;
                }
                newSeats.Add(new Seat
                {
                    RoomId = roomId,
                    Row = r.ToString(),
                    Number = n,
                    Type = type,
                    IsAvailable = true
                });
                created++;
            }
        }

        if (newSeats.Count > 0)
        {
            _dbContext.Seats.AddRange(newSeats);
            await _dbContext.SaveChangesAsync();
        }

        TempData["Success"] = $"Đã tạo {created} ghế, bỏ qua {skipped} ghế trùng";
        return RedirectToAction(nameof(RoomDetails), new { id = room.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatCreateRow(
        int roomId,
        [FromForm] string row,
        [FromForm] int startNumber,
        [FromForm] int seatsPerRow,
        [FromForm] SeatType type)
    {
        if (string.IsNullOrWhiteSpace(row) || startNumber <= 0 || seatsPerRow <= 0)
        {
            TempData["Error"] = "Thông số hàng ghế không hợp lệ";
            return RedirectToAction(nameof(RoomDetails), new { id = roomId });
        }

        var letter = char.ToUpper(row.Trim()[0]).ToString();

        var existing = await _dbContext.Seats
            .Where(s => s.RoomId == roomId && s.Row == letter)
            .Select(s => s.Number)
            .ToListAsync();
        var existingSet = new HashSet<int>(existing);

        var seats = new List<Seat>();
        for (int n = startNumber; n < startNumber + seatsPerRow; n++)
        {
            if (existingSet.Contains(n))
            {
                continue;
            }
            seats.Add(new Seat
            {
                RoomId = roomId,
                Row = letter,
                Number = n,
                Type = type,
                IsAvailable = true,
                IsActive = true // Đảm bảo IsActive được set
            });
        }

        if (seats.Count > 0)
        {
            _dbContext.Seats.AddRange(seats);
            await _dbContext.SaveChangesAsync();
            TempData["Success"] = $"Đã thêm {seats.Count} ghế cho hàng {letter}";
        }
        else
        {
            TempData["Error"] = $"Hàng {letter} đã tồn tại đầy đủ";
        }

        return RedirectToAction(nameof(RoomDetails), new { id = roomId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatDeleteRow(int roomId, [FromForm] string row)
    {
        if (string.IsNullOrWhiteSpace(row))
        {
            return RedirectToAction(nameof(RoomDetails), new { id = roomId });
        }
        var letter = char.ToUpper(row.Trim()[0]).ToString();
        var toDelete = await _dbContext.Seats.Where(s => s.RoomId == roomId && s.Row == letter).ToListAsync();
        if (toDelete.Count == 0)
        {
            TempData["Error"] = $"Không tìm thấy ghế ở hàng {letter}";
            return RedirectToAction(nameof(RoomDetails), new { id = roomId });
        }
        _dbContext.Seats.RemoveRange(toDelete);
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa {toDelete.Count} ghế ở hàng {letter}";
        return RedirectToAction(nameof(RoomDetails), new { id = roomId });
    }

    [HttpGet]
    public async Task<IActionResult> RoomDetails(int id)
    {
        var room = await _dbContext.Rooms
            .Include(r => r.Cinema)
            .Include(r => r.Seats)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (room == null)
        {
            return NotFound();
        }
        ViewBag.SeatTypes = Enum.GetValues(typeof(SeatType));
        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomUpdate(int id, [FromForm] string name, [FromForm] int capacity, [FromForm] bool isActive = true)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == id);
        if (room == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(name) || capacity <= 0)
        {
            TempData["Error"] = "Tên phòng và sức chứa phải hợp lệ";
            return RedirectToAction(nameof(CinemaDetails), new { id = room.CinemaId });
        }

        room.Name = name.Trim();
        room.Capacity = capacity;
        room.IsActive = isActive;
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật phòng";
        return RedirectToAction(nameof(CinemaDetails), new { id = room.CinemaId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomDelete(int id)
    {
        var room = await _dbContext.Rooms.Include(r => r.Seats).FirstOrDefaultAsync(r => r.Id == id);
        if (room == null)
        {
            return NotFound();
        }

        var cinemaId = room.CinemaId;
        _dbContext.Seats.RemoveRange(room.Seats);
        _dbContext.Rooms.Remove(room);
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã xóa phòng";
        return RedirectToAction(nameof(CinemaDetails), new { id = cinemaId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatUpdate(int id, [FromForm] string row, [FromForm] int number, [FromForm] SeatType type, [FromForm] bool? isAvailable)
    {
        var seat = await _dbContext.Seats.Include(s => s.Room).FirstOrDefaultAsync(s => s.Id == id);
        if (seat == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(row) || number <= 0)
        {
            TempData["Error"] = "Hàng ghế và số ghế phải hợp lệ";
            return RedirectToAction(nameof(RoomDetails), new { id = seat.RoomId });
        }

        seat.Row = row.Trim().ToUpper();
        seat.Number = number;
        seat.Type = type;
        seat.IsAvailable = isAvailable == true;
        try
        {
            await _dbContext.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật ghế";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Ghế trùng trong cùng phòng";
        }
        return RedirectToAction(nameof(RoomDetails), new { id = seat.RoomId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeatDelete(int id)
    {
        var seat = await _dbContext.Seats.Include(s => s.Room).FirstOrDefaultAsync(s => s.Id == id);
        if (seat == null)
        {
            return NotFound();
        }
        var roomId = seat.RoomId;
        _dbContext.Seats.Remove(seat);
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã xóa ghế";
        return RedirectToAction(nameof(RoomDetails), new { id = roomId });
    }
    // --------------------- End Details ---------------------


    // --------------------- Movie CRUD ---------------------
    [HttpGet]
    public async Task<IActionResult> Movie()
    {
        var movies = await _dbContext.Movies
            .AsNoTracking()
            .OrderByDescending(m => m.Id)
            .ToListAsync();
        return View(movies);
    }

    [HttpGet]
    public IActionResult MovieCreate()
    {
        ViewBag.MovieStatuses = Enum.GetValues(typeof(MovieStatus));
        var model = new Movie { ReleaseDate = DateTime.Today, Status = MovieStatus.Upcoming };
        return View("MovieForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MovieCreate(Movie model)
    {
        if (model.DurationMinutes <= 0)
        {
            ModelState.AddModelError(nameof(model.DurationMinutes), "Thời lượng phải > 0");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MovieStatuses = Enum.GetValues(typeof(MovieStatus));
            return View("MovieForm", model);
        }

        _dbContext.Movies.Add(model);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Movie));
    }

    [HttpGet]
    public async Task<IActionResult> MovieEdit(int id)
    {
        var movie = await _dbContext.Movies.FindAsync(id);
        if (movie == null)
        {
            return NotFound();
        }
        ViewBag.MovieStatuses = Enum.GetValues(typeof(MovieStatus));
        return View("MovieForm", movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MovieEdit(int id, Movie model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (model.DurationMinutes <= 0)
        {
            ModelState.AddModelError(nameof(model.DurationMinutes), "Thời lượng phải > 0");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MovieStatuses = Enum.GetValues(typeof(MovieStatus));
            return View("MovieForm", model);
        }

        var existing = await _dbContext.Movies.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        existing.Title = model.Title;
        existing.Director = model.Director;
        existing.Cast = model.Cast;
        existing.DurationMinutes = model.DurationMinutes;
        existing.ReleaseDate = model.ReleaseDate;
        existing.Genre = model.Genre;
        existing.BannerUrl = model.BannerUrl;
        existing.PosterUrl = model.PosterUrl;
        existing.TrailerUrl = model.TrailerUrl;
        existing.Language = model.Language;
        existing.Age = model.Age;
        existing.Description = model.Description;
        existing.Status = model.Status;

        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Movie));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MovieDelete(int id)
    {
        var movie = await _dbContext.Movies.FindAsync(id);
        if (movie == null)
        {
            return NotFound();
        }
        var hasShowtimes = await _dbContext.Showtimes.AnyAsync(s => s.MovieId == id);
        if (hasShowtimes)
        {
            ModelState.AddModelError(string.Empty, "Không thể xóa phim đang có lịch chiếu");
            var movies = await _dbContext.Movies.AsNoTracking().ToListAsync();
            return View("Movie", movies);
        }

        _dbContext.Movies.Remove(movie);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Movie));
    }

    // --------------------- Showtime CRUD ---------------------
    [HttpGet]
    public async Task<IActionResult> Showtime()
    {
        // Filters from query string
        int? movieId = null;
        int tempMovie;
        if (int.TryParse(HttpContext.Request.Query["movieId"], out tempMovie)) movieId = tempMovie;
        int? roomId = null;
        int tempRoom;
        if (int.TryParse(HttpContext.Request.Query["roomId"], out tempRoom)) roomId = tempRoom;
        DateTime? date = null;
        if (DateTime.TryParse(HttpContext.Request.Query["date"], out var d)) date = d.Date;
        string region = HttpContext.Request.Query["region"].ToString();
        int? cinemaId = null;
        int tempCinema;
        if (int.TryParse(HttpContext.Request.Query["cinemaId"], out tempCinema)) cinemaId = tempCinema;
        

        // Pagination params
        int page = 1; int pageSize = 10;
        int.TryParse(HttpContext.Request.Query["page"], out page);
        int.TryParse(HttpContext.Request.Query["pageSize"], out pageSize);
        if (page <= 0) page = 1; if (pageSize <= 0 || pageSize > 100) pageSize = 10;

        // Populate dropdowns
        await LoadShowtimeDropdownsAsync();
        // Extra dropdowns
        var cinemasList = await _dbContext.Cinemas.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        ViewBag.Cinemas = new SelectList(cinemasList, "Id", "Name", cinemaId);
        var regionsList = await _dbContext.Cinemas.AsNoTracking()
            .Where(c => c.Region != null && c.Region != "")
            .Select(c => c.Region!).Distinct().OrderBy(r => r).ToListAsync();
        ViewBag.Regions = new SelectList(regionsList, region);


        var query = _dbContext.Showtimes
            .Include(s => s.Movie)
            .Include(s => s.Room).ThenInclude(r => r.Cinema)
            .AsNoTracking()
            .AsQueryable();

        if (movieId.HasValue) query = query.Where(s => s.MovieId == movieId);
        if (roomId.HasValue) query = query.Where(s => s.RoomId == roomId);
        if (cinemaId.HasValue) query = query.Where(s => s.Room.CinemaId == cinemaId);
        if (!string.IsNullOrWhiteSpace(region)) query = query.Where(s => s.Room.Cinema.Region == region);

        if (date.HasValue)
        {
            var day = date.Value.Date;
            query = query.Where(s => s.StartTime.Date == day);
        }

        var totalCount = await query.CountAsync();
        var showtimes = await query
            .OrderByDescending(s => s.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = totalCount;

        return View(showtimes);
    }

    private async Task LoadShowtimeDropdownsAsync()
    {
        var movies = await _dbContext.Movies.AsNoTracking().OrderBy(m => m.Title).ToListAsync();
        var rooms = await _dbContext.Rooms
            .Include(r => r.Cinema)
            .AsNoTracking()
            .OrderBy(r => r.Cinema.Name)
            .ThenBy(r => r.Name)
            .ToListAsync();
        ViewBag.Movies = new SelectList(movies, "Id", "Title");
        ViewBag.Rooms = new SelectList(rooms.Select(r => new { r.Id, Label = $"{r.Cinema.Name} - {r.Name}" }), "Id", "Label");
    }

    private async Task ValidateShowtime(Showtime model)
    {
        if (model.EndTime <= model.StartTime)
        {
            ModelState.AddModelError(nameof(model.EndTime), "Giờ kết thúc phải sau giờ bắt đầu");
        }
        if (model.ValidTo < model.ValidFrom)
        {
            ModelState.AddModelError(nameof(model.ValidTo), "Thời hạn kết thúc phải sau thời hạn bắt đầu");
        }
        if (model.TicketPrice <= 0)
        {
            ModelState.AddModelError(nameof(model.TicketPrice), "Giá vé phải lớn hơn 0");
        }

        // Check khung giờ chiếu (8:00 - 23:00)
        var startHour = model.StartTime.Hour;
        var endHour = model.EndTime.Hour;
        
        // Kiểm tra giờ bắt đầu phải >= 8h
        if (startHour < 8)
        {
            ModelState.AddModelError(nameof(model.StartTime), "Giờ chiếu phải từ 8:00 trở đi");
        }
        
        // Kiểm tra giờ kết thúc phải <= 23h (23:59)
        if (endHour > 23 || (endHour == 23 && model.EndTime.Minute > 0))
        {
            ModelState.AddModelError(nameof(model.EndTime), "Giờ kết thúc phải trước 24:00");
        }

        // Get movie release date + duration
        var movie = await _dbContext.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == model.MovieId);
        if (movie != null)
        {
            // ValidFrom >= ngày phát hành phim
            if (model.ValidFrom.Date < movie.ReleaseDate.Date)
            {
                ModelState.AddModelError(nameof(model.ValidFrom),
                    $"Thời hạn bắt đầu phải từ ngày phát hành phim ({movie.ReleaseDate:dd/MM/yyyy}) trở đi");
            }
            // ValidTo >= ngày phát hành phim
            if (model.ValidTo.Date < movie.ReleaseDate.Date)
            {
                ModelState.AddModelError(nameof(model.ValidTo),
                    $"Thời hạn kết thúc phải từ ngày phát hành phim ({movie.ReleaseDate:dd/MM/yyyy}) trở đi");
            }
            // StartTime >= ngày phát hành phim
            if (model.StartTime.Date < movie.ReleaseDate.Date)
            {
                ModelState.AddModelError(nameof(model.StartTime),
                    $"Thời điểm chiếu phải từ ngày phát hành phim ({movie.ReleaseDate:dd/MM/yyyy}) trở đi");
            }
            // EndTime >= ngày phát hành phim
            if (model.EndTime.Date < movie.ReleaseDate.Date)
            {
                ModelState.AddModelError(nameof(model.EndTime),
                    $"Thời điểm kết thúc phải từ ngày phát hành phim ({movie.ReleaseDate:dd/MM/yyyy}) trở đi");
            }

            // Kiểm tra thời lượng phim
            if (movie.DurationMinutes > 0)
            {
                var expectedEnd = model.StartTime.AddMinutes(movie.DurationMinutes);
                var timeDiff = Math.Abs((model.EndTime - expectedEnd).TotalMinutes);
                
                // Cho phép sai lệch tối đa 2 phút
                if (timeDiff > 2)
                {
                    ModelState.AddModelError(nameof(model.EndTime),
                        $"Thời gian chiếu phải đúng theo thời lượng phim ({movie.DurationMinutes} phút). " +
                        $"Dự kiến kết thúc: {expectedEnd:dd/MM/yyyy HH:mm}");
                }
            }
        }

        // Ensure Start/End nằm trong khoảng ValidFrom - ValidTo
        if (model.StartTime.Date < model.ValidFrom.Date || model.StartTime.Date > model.ValidTo.Date)
        {
            ModelState.AddModelError(nameof(model.StartTime),
                "Thời điểm chiếu nằm ngoài khoảng cho phép (ValidFrom - ValidTo)");
        }
        if (model.EndTime.Date < model.ValidFrom.Date || model.EndTime.Date > model.ValidTo.Date)
        {
            ModelState.AddModelError(nameof(model.EndTime),
                "Thời điểm kết thúc nằm ngoài khoảng cho phép (ValidFrom - ValidTo)");
        }
    }



    private async Task<bool> HasOverlapAsync(Showtime showtime, int? excludeId = null)
    {
        // Only check overlaps on the same day and same room
        var day = showtime.StartTime.Date;
        return await _dbContext.Showtimes.AnyAsync(s =>
            s.RoomId == showtime.RoomId && (excludeId == null || s.Id != excludeId) &&
            s.StartTime.Date == day &&
            s.StartTime < showtime.EndTime && s.EndTime > showtime.StartTime);
    }

    [HttpGet]
    public async Task<IActionResult> ShowtimeCreate()
    {
        await LoadShowtimeDropdownsAsync();
        var now = DateTime.Now;

        // Chọn mặc định bản ghi đầu tiên để tránh select trống khiến client-side required chặn submit
        var firstMovie = await _dbContext.Movies.AsNoTracking().OrderBy(m => m.Title).Select(m => m.Id).FirstOrDefaultAsync();
        var firstRoom = await _dbContext.Rooms.AsNoTracking().OrderBy(r => r.Cinema.Name).ThenBy(r => r.Name).Select(r => r.Id).FirstOrDefaultAsync();

        var model = new Showtime
        {
            MovieId = firstMovie,
            RoomId = firstRoom,
            StartTime = now.AddHours(1),
            EndTime = now.AddHours(3),
            ValidFrom = now.Date,
            ValidTo = now.Date,
            TicketPrice = 80000
        };
        return View("ShowtimeForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ShowtimeCreate(Showtime model)
    {
        await ValidateShowtime(model);

        if (!ModelState.IsValid)
        {
            await LoadShowtimeDropdownsAsync();
            return View("ShowtimeForm", model);
        }

        if (await HasOverlapAsync(model))
        {
            ModelState.AddModelError(string.Empty, "Trùng giờ chiếu trong cùng phòng");
            await LoadShowtimeDropdownsAsync();
            return View("ShowtimeForm", model);
        }

        _dbContext.Showtimes.Add(model);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Showtime));
    }

    [HttpGet]
    public async Task<IActionResult> ShowtimeEdit(int id)
    {
        var showtime = await _dbContext.Showtimes.FindAsync(id);
        if (showtime == null)
        {
            return NotFound();
        }

        await LoadShowtimeDropdownsAsync();
        return View("ShowtimeForm", showtime);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ShowtimeEdit(int id, Showtime model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await ValidateShowtime(model);

        if (!ModelState.IsValid)
        {
            await LoadShowtimeDropdownsAsync();
            return View("ShowtimeForm", model);
        }

        if (await HasOverlapAsync(model, id))
        {
            ModelState.AddModelError(string.Empty, "Trùng giờ chiếu trong cùng phòng");
            await LoadShowtimeDropdownsAsync();
            return View("ShowtimeForm", model);
        }

        var existing = await _dbContext.Showtimes.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        existing.MovieId = model.MovieId;
        existing.RoomId = model.RoomId;
        existing.StartTime = model.StartTime;
        existing.EndTime = model.EndTime;
        existing.ValidFrom = model.ValidFrom;
        existing.ValidTo = model.ValidTo;
        existing.TicketPrice = model.TicketPrice;

        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Showtime));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ShowtimeDelete(int id)
    {
        var showtime = await _dbContext.Showtimes.FindAsync(id);
        if (showtime == null)
        {
            return NotFound();
        }

        _dbContext.Showtimes.Remove(showtime);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Showtime));
    }

    // Booking Controller
    public async Task<IActionResult> Ticket()
    {
        try
        {
            var tickets = await _dbContext.Tickets
                .Include(t => t.Booking)
                    .ThenInclude(b => b.User)
                .Include(t => t.Booking)
                    .ThenInclude(b => b.Showtime)
                        .ThenInclude(s => s.Movie)
                .Include(t => t.Booking)
                    .ThenInclude(b => b.Showtime)
                        .ThenInclude(s => s.Room)
                            .ThenInclude(r => r.Cinema)
                .Include(t => t.Seat)
                .Include(t => t.Booking)
                    .ThenInclude(b => b.Payment)
                .OrderByDescending(t => t.Booking.CreatedAt)
                .ToListAsync();

            return View(tickets);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải danh sách vé");
            TempData["Error"] = "Có lỗi xảy ra khi tải danh sách vé";
            return View(new List<Ticket>());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsPaid(int bookingId)
    {
        try
        {
            var booking = await _dbContext.Bookings
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
            }

            booking.Payment.Status = "Success";
            booking.Payment.PaidAt = DateTime.UtcNow;
            booking.Status = BookingStatus.Confirmed;

            await _dbContext.SaveChangesAsync();

            return Json(new { success = true, message = "Đã cập nhật trạng thái thanh toán" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật trạng thái thanh toán");
            return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật trạng thái thanh toán" });
        }
    }
    
    // Even Controller
    public IActionResult Event()
    {
        return View();
    }

    // Account Controller
    public IActionResult Account()
    {
        var users = _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ToList();
        return View(users);
    }

    [HttpGet]
    public IActionResult AccountCreate()
    {
        if (!IsSuperAdmin()) return View("AccessDenied");
        ViewBag.Roles = _dbContext.Roles.AsNoTracking().OrderBy(r => r.Name).ToList();
        return View("AccountForm", new User());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountCreate(User model, string confirmPassword, int[] roleIds)
    {
        if (!IsSuperAdmin()) return View("AccessDenied");

        if (string.IsNullOrWhiteSpace(model.PasswordHash))
        {
            ModelState.AddModelError(nameof(model.PasswordHash), "Mật khẩu là bắt buộc");
        }
        if (model.PasswordHash != confirmPassword)
        {
            ModelState.AddModelError(string.Empty, "Mật khẩu xác nhận không khớp");
        }
        if (await _dbContext.Users.AnyAsync(u => u.Username == model.Username))
        {
            ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại");
        }
        if (await _dbContext.Users.AnyAsync(u => u.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Roles = _dbContext.Roles.AsNoTracking().OrderBy(r => r.Name).ToList();
            return View("AccountForm", model);
        }

        // hash password using same method as AuthController
        model.PasswordHash = HashPassword(model.PasswordHash);
        model.CreatedAt = DateTime.Now;
        _dbContext.Users.Add(model);
        await _dbContext.SaveChangesAsync();

        if (roleIds != null && roleIds.Length > 0)
        {
            var userRoles = roleIds.Select(rid => new UserRole
            {
                UserId = model.Id,
                RoleId = rid,
                AssignedAt = DateTime.Now
            }).ToList();
            _dbContext.UserRoles.AddRange(userRoles);
            await _dbContext.SaveChangesAsync();
        }

        TempData["Success"] = "Đã tạo tài khoản";
        return RedirectToAction(nameof(Account));
    }

    [HttpGet]
    public async Task<IActionResult> AccountEdit(int id)
    {
        if (!IsSuperAdmin()) return View("AccessDenied");
        var user = await _dbContext.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        ViewBag.Roles = _dbContext.Roles.AsNoTracking().OrderBy(r => r.Name).ToList();
        ViewBag.SelectedRoleIds = user.UserRoles.Select(ur => ur.RoleId).ToArray();
        return View("AccountForm", user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountEdit(User model, string? newPassword, string? confirmPassword, int[] roleIds)
    {
        if (!IsSuperAdmin()) return View("AccessDenied");
        if (model == null || model.Id <= 0) return BadRequest();

        // PasswordHash is required on model, but for edit we allow empty (no change)
        ModelState.Remove("PasswordHash");

        var existing = await _dbContext.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == model.Id);
        if (existing == null) return NotFound();

        if (await _dbContext.Users.AnyAsync(u => u.Username == model.Username && u.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại");
        }
        if (await _dbContext.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại");
        }
        if (!string.IsNullOrEmpty(newPassword) && newPassword != (confirmPassword ?? string.Empty))
        {
            ModelState.AddModelError(string.Empty, "Mật khẩu xác nhận không khớp");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Roles = _dbContext.Roles.AsNoTracking().OrderBy(r => r.Name).ToList();
            ViewBag.SelectedRoleIds = roleIds;
            return View("AccountForm", model);
        }

        existing.Username = model.Username;
        existing.Email = model.Email;
        existing.FullName = model.FullName;
        existing.PhoneNumber = model.PhoneNumber;
        existing.IsActive = model.IsActive;
        if (!string.IsNullOrEmpty(newPassword))
        {
            existing.PasswordHash = HashPassword(newPassword);
        }
        // update roles
        _dbContext.UserRoles.RemoveRange(existing.UserRoles);
        if (roleIds != null && roleIds.Length > 0)
        {
            var userRoles = roleIds.Select(rid => new UserRole
            {
                UserId = existing.Id,
                RoleId = rid,
                AssignedAt = DateTime.Now
            }).ToList();
            _dbContext.UserRoles.AddRange(userRoles);
        }
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật tài khoản";
        return RedirectToAction(nameof(Account));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountDelete(int id)
    {
        if (!IsSuperAdmin()) return View("AccessDenied");
        var currentUserId = HttpContext.Session.GetString("UserId");
        if (currentUserId != null && int.Parse(currentUserId) == id)
        {
            TempData["Error"] = "Không thể tự xóa chính mình";
            return RedirectToAction(nameof(Account));
        }
        var user = await _dbContext.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        _dbContext.UserRoles.RemoveRange(user.UserRoles);
        _dbContext.Users.Remove(user);
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã xóa tài khoản";
        return RedirectToAction(nameof(Account));
    }

    private string HashPassword(string password)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    // --------------------- End Details ---------------------


    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
