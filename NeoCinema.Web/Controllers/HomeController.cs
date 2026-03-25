using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NeoCinema.Core.Models;
using NeoCinema.Core.Enums;
using NeoCinema.Data;

namespace NeoCinema.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly NeoCinemaDBContext _dbContext;

    public HomeController(ILogger<HomeController> logger, NeoCinemaDBContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ErrorMessage = "Vui lòng nhập đầy đủ thông tin";
                return View();
            }

            var user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == password);

            if (user == null)
            {
                ViewBag.ErrorMessage = "Email hoặc mật khẩu không đúng";
                return View();
            }

            // Lưu thông tin user vào session
            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("UserName", user.FullName);
            HttpContext.Session.SetString("UserEmail", user.Email);

            // Redirect to return URL if exists, otherwise go to Index
            var returnUrl = TempData["ReturnUrl"]?.ToString();
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Login action");
            ViewBag.ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            return View();
        }
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Register(string username, string fullName, string phoneNumber, string email, string password, string confirmPassword)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName) || 
                string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(email) || 
                string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ViewBag.ErrorMessage = "Vui lòng nhập đầy đủ thông tin";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.ErrorMessage = "Mật khẩu xác nhận không khớp";
                return View();
            }

            // Kiểm tra email đã tồn tại chưa
            var existingUser = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == email);

            if (existingUser != null)
            {
                ViewBag.ErrorMessage = "Email này đã được sử dụng";
                return View();
            }

            // Tạo user mới
            var newUser = new User
            {
                Username = username,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                Email = email,
                PasswordHash = password,
                CreatedAt = DateTime.Now
            };

            _dbContext.Users.Add(newUser);
            await _dbContext.SaveChangesAsync();

            ViewBag.SuccessMessage = "Đăng ký thành công! Vui lòng đăng nhập";
            return RedirectToAction("Login");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Register action");
            ViewBag.ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            return View();
        }
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index");
    }


    public async Task<IActionResult> Index()
    {
        var nowShowing = await _dbContext.Movies
            .AsNoTracking()
            .Where(m => m.Status == NeoCinema.Core.Enums.MovieStatus.NowShowing)
            .OrderByDescending(m => m.ReleaseDate)
            .Take(12)
            .ToListAsync();

        var upcoming = await _dbContext.Movies
            .AsNoTracking()
            .Where(m => m.Status == NeoCinema.Core.Enums.MovieStatus.Upcoming)
            .OrderBy(m => m.ReleaseDate)
            .Take(12)
            .ToListAsync();

        ViewBag.NowShowing = nowShowing;
        ViewBag.Upcoming = upcoming;
        return View();
    }

    public async Task<IActionResult> MovieDetail(int id)
    {
        try
        {
            var movie = await _dbContext.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound($"Movie with ID {id} not found");
            }

            // Get showtimes for this movie
            var showtimes = await _dbContext.Showtimes
                .Include(s => s.Room).ThenInclude(r => r.Cinema)
                .AsNoTracking()
                .Where(s => s.MovieId == id)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            ViewBag.Showtimes = showtimes;
            return View(movie);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MovieDetail action");
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    public async Task<IActionResult> MovieTicketPlan(int id)
    {
        // Kiểm tra đăng nhập
        var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
        {
            TempData["ErrorMessage"] = "Vui lòng đăng nhập để đặt vé";
            TempData["ReturnUrl"] = $"/Home/MovieTicketPlan/{id}";
            return RedirectToAction("Login");
        }

        try
        {
            var movie = await _dbContext.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound($"Movie with ID {id} not found");
            }

            // Lấy showtimes cho phim này
            var showtimes = await _dbContext.Showtimes
                .Include(s => s.Room).ThenInclude(r => r.Cinema)
                .AsNoTracking()
                .Where(s => s.MovieId == id)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            // Lấy danh sách rạp
            var cinemas = await _dbContext.Cinemas
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Showtimes = showtimes;
            ViewBag.Cinemas = cinemas;
            return View(movie);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MovieTicketPlan action");
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }
    public async Task<IActionResult> MovieSeatPlan(int id)
    {
        // Debug logging
        _logger.LogInformation($"MovieSeatPlan called with id: {id}");
        
        // Kiểm tra id
        if (id <= 0)
        {
            _logger.LogWarning($"Invalid id: {id}");
            return NotFound($"Invalid showtime ID: {id}");
        }

        // Kiểm tra đăng nhập
        var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
        {
            TempData["ErrorMessage"] = "Vui lòng đăng nhập để đặt vé";
            TempData["ReturnUrl"] = $"/Home/MovieSeatPlan/{id}";
            return RedirectToAction("Login");
        }

        try
        {
            // Debug: Kiểm tra tất cả showtimes
            var allShowtimes = await _dbContext.Showtimes
                .AsNoTracking()
                .Select(s => new { s.Id, s.StartTime, s.MovieId, s.RoomId })
                .ToListAsync();
            
            _logger.LogInformation($"Total showtimes in database: {allShowtimes.Count}");
            foreach (var st in allShowtimes)
            {
                _logger.LogInformation($"Showtime ID: {st.Id}, StartTime: {st.StartTime}, MovieId: {st.MovieId}, RoomId: {st.RoomId}");
            }

            var showtime = await _dbContext.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room).ThenInclude(r => r.Cinema)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (showtime == null)
            {
                _logger.LogWarning($"Showtime with ID {id} not found in database");
                return NotFound($"Showtime with ID {id} not found");
            }

            // Lấy danh sách ghế cho phòng này và kiểm tra trạng thái đặt vé
            var seats = await _dbContext.Seats
                .AsNoTracking()
                .Where(s => s.RoomId == showtime.RoomId)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Number)
                .ToListAsync();

            // Kiểm tra ghế nào đã được đặt cho showtime này
            var bookedSeatIds = await _dbContext.Tickets
                .AsNoTracking()
                .Where(t => t.Booking.ShowtimeId == showtime.Id)
                .Select(t => t.SeatId)
                .ToListAsync();

            // Cập nhật trạng thái IsAvailable cho từng ghế
            foreach (var seat in seats)
            {
                seat.IsAvailable = !bookedSeatIds.Contains(seat.Id);
            }

            ViewBag.Seats = seats;
            return View(showtime);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MovieSeatPlan action");
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    // Debug action để kiểm tra database
    public async Task<IActionResult> DebugShowtimes()
    {
        try
        {
            var showtimes = await _dbContext.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .AsNoTracking()
                .ToListAsync();

            var result = showtimes.Select(s => new {
                Id = s.Id,
                MovieTitle = s.Movie?.Title,
                RoomName = s.Room?.Name,
                StartTime = s.StartTime,
                Price = s.TicketPrice
            }).ToList();

            return Json(new { 
                Count = result.Count, 
                Showtimes = result 
            });
        }
        catch (Exception ex)
        {
            return Json(new { Error = ex.Message });
        }
    }



    public async Task<IActionResult> Checkout(int showtimeId, string seatIds)
    {
        try
        {
            // Kiểm tra đăng nhập
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để đặt vé";
                return RedirectToAction("Login", "Auth");
            }

            // Lấy thông tin user từ database
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

            if (user == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Login", "Auth");
            }

            // Lấy thông tin showtime
            var showtime = await _dbContext.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room).ThenInclude(r => r.Cinema)
                .FirstOrDefaultAsync(s => s.Id == showtimeId);

            if (showtime == null)
            {
                return NotFound("Showtime không tồn tại");
            }

            // Lấy thông tin ghế đã chọn
            var seatIdList = seatIds?.Split(',').Select(int.Parse).ToList() ?? new List<int>();
            var selectedSeats = await _dbContext.Seats
                .Where(s => seatIdList.Contains(s.Id))
                .ToListAsync();

            // Tạo ViewModel cho Checkout
            var checkoutModel = new
            {
                Showtime = showtime,
                Movie = showtime.Movie,
                Room = showtime.Room,
                SelectedSeats = selectedSeats,
                StartTime = showtime.StartTime,
                Price = showtime.TicketPrice,
                User = user
            };

            return View(checkoutModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải trang Checkout");
            return RedirectToAction("Index");
        }
    }

    [HttpPost]
    public async Task<IActionResult> ProcessPayment(int showtimeId, string seatIds, string paymentMethod)
    {
        try
        {
            // Lấy thông tin showtime
            var showtime = await _dbContext.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.Id == showtimeId);

            if (showtime == null)
            {
                TempData["Error"] = "Showtime không tồn tại";
                return RedirectToAction("Index");
            }

            // Lấy thông tin ghế đã chọn
            var seatIdList = seatIds?.Split(',').Select(int.Parse).ToList() ?? new List<int>();
            var selectedSeats = await _dbContext.Seats
                .Where(s => seatIdList.Contains(s.Id))
                .ToListAsync();

            if (!selectedSeats.Any())
            {
                TempData["Error"] = "Không có ghế nào được chọn";
                return RedirectToAction("Index");
            }

            // Tính tổng tiền
            var seatPrices = new Dictionary<string, decimal>
            {
                { "Standard", 80000 },
                { "VIP", 85000 },
                { "Couple", 90000 }
            };

            decimal totalAmount = 0;
            foreach (var seat in selectedSeats)
            {
                var seatPrice = seatPrices.ContainsKey(seat.Type.ToString()) ? seatPrices[seat.Type.ToString()] : 80000;
                totalAmount += seatPrice;
            }

            // Kiểm tra đăng nhập
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để đặt vé";
                return RedirectToAction("Login", "Auth");
            }

            // Tạo booking (sử dụng thông tin user đã đăng nhập)
            var booking = new Booking
            {
                UserId = int.Parse(userId), // Lấy UserId từ session
                ShowtimeId = showtimeId,
                TotalAmount = totalAmount,
                Status = BookingStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _dbContext.Bookings.Add(booking);
            await _dbContext.SaveChangesAsync();

            // Tạo payment
            var payment = new Payment
            {
                BookingId = booking.Id,
                Amount = totalAmount,
                Method = paymentMethod,
                Status = "Pending"
            };

            _dbContext.Payments.Add(payment);

            // Tạo tickets
            foreach (var seat in selectedSeats)
            {
                var seatPrice = seatPrices.ContainsKey(seat.Type.ToString()) ? seatPrices[seat.Type.ToString()] : 80000;
                
                var ticket = new Ticket
                {
                    BookingId = booking.Id,
                    SeatId = seat.Id,
                    Price = seatPrice
                };

                _dbContext.Tickets.Add(ticket);
            }

            await _dbContext.SaveChangesAsync();

            // Cập nhật ghế thành đã đặt
            foreach (var seat in selectedSeats)
            {
                seat.IsAvailable = false;
            }
            await _dbContext.SaveChangesAsync();

            // Chuyển đến trang xác nhận
            TempData["Success"] = $"Đặt vé thành công! Mã đặt vé: NEO{booking.Id}";
            return RedirectToAction("BookingConfirmation", new { bookingId = booking.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý thanh toán");
            TempData["Error"] = "Có lỗi xảy ra khi xử lý thanh toán. Vui lòng thử lại.";
            return RedirectToAction("Index");
        }
    }

    public async Task<IActionResult> BookingConfirmation(int bookingId)
    {
        try
        {
            var booking = await _dbContext.Bookings
                .Include(b => b.User)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
                .Include(b => b.Payment)
                .Include(b => b.Tickets)
                    .ThenInclude(t => t.Seat)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return NotFound("Booking không tồn tại");
            }

            return View(booking);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải trang xác nhận booking");
            return RedirectToAction("Index");
        }
    }

  public async Task<IActionResult> Movie()
{
    var nowShowing = await _dbContext.Movies
        .AsNoTracking()
        .Where(m => m.Status == NeoCinema.Core.Enums.MovieStatus.NowShowing)
        .OrderByDescending(m => m.ReleaseDate)
        .ToListAsync();

    var upcoming = await _dbContext.Movies
        .AsNoTracking()
        .Where(m => m.Status == NeoCinema.Core.Enums.MovieStatus.Upcoming)
        .OrderBy(m => m.ReleaseDate)
        .ToListAsync();

    ViewBag.NowShowing = nowShowing;
    ViewBag.Upcoming = upcoming;

    return View();
}

    public IActionResult TicketPriceList()
    {
        return View();
    }
    public IActionResult News()
    {
        return View();
    }
    public IActionResult About()
    {
        return View();
    }
    public IActionResult Contact()
    {
        return View();
    }


    // Profile actions
    public async Task<IActionResult> Profile()
    {
        try
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

            if (user == null)
            {
                return NotFound("Không tìm thấy thông tin người dùng");
            }

            return View(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải trang profile");
            return RedirectToAction("Index");
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        try
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

            if (user == null)
            {
                return NotFound("Không tìm thấy thông tin người dùng");
            }

            return View(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải trang edit profile");
            return RedirectToAction("Index");
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditProfile(User model)
    {
        try
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

            if (user == null)
            {
                return NotFound("Không tìm thấy thông tin người dùng");
            }

            // Cập nhật thông tin
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;

            _dbContext.Users.Update(user);
            await _dbContext.SaveChangesAsync();

            // Cập nhật session
            HttpContext.Session.SetString("UserName", user.FullName);

            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Profile");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật profile");
            TempData["Error"] = "Có lỗi xảy ra khi cập nhật thông tin";
            return View(model);
        }
    }

    // Booking history
    public async Task<IActionResult> BookingHistory()
    {
        try
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var bookings = await _dbContext.Bookings
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
                .Include(b => b.Payment)
                .Include(b => b.Tickets)
                    .ThenInclude(t => t.Seat)
                .Where(b => b.UserId.ToString() == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải lịch sử đặt vé");
            return RedirectToAction("Index");
        }
    }

    // My bookings
    public async Task<IActionResult> MyBookings()
    {
        try
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var bookings = await _dbContext.Bookings
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
                .Include(b => b.Payment)
                .Include(b => b.Tickets)
                    .ThenInclude(t => t.Seat)
                .Where(b => b.UserId.ToString() == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tải vé của tôi");
            return RedirectToAction("Index");
        }
    }

    // Settings
    public IActionResult Settings()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
