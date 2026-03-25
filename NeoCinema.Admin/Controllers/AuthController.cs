using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NeoCinema.Core.Models;
using NeoCinema.Data;
using System.Security.Cryptography;
using System.Text;

namespace NeoCinema.Admin.Controllers
{
    public class AuthController : Controller
    {
        private readonly NeoCinemaDBContext _dbContext;
        private readonly ILogger<AuthController> _logger;

        public AuthController(NeoCinemaDBContext dbContext, ILogger<AuthController> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetString("UserId") != null)
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError(string.Empty, "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            var user = await _dbContext.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

            if (user == null || !VerifyPassword(password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
            }

            // If SupAdmin account, ensure it has SuperAdmin role
            if (string.Equals(user.Username, "SupAdmin", StringComparison.OrdinalIgnoreCase))
            {
                var superRole = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Name == "SuperAdmin");
                if (superRole == null)
                {
                    superRole = new Role { Name = "SuperAdmin", Description = "Toàn quyền hệ thống", IsActive = true, CreatedAt = DateTime.Now };
                    _dbContext.Roles.Add(superRole);
                    await _dbContext.SaveChangesAsync();
                }
                var hasRole = user.UserRoles.Any(ur => ur.RoleId == superRole.Id);
                if (!hasRole)
                {
                    _dbContext.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = superRole.Id, AssignedAt = DateTime.Now });
                    await _dbContext.SaveChangesAsync();
                    // refresh roles navigation
                    _dbContext.Entry(user).Collection(u => u.UserRoles).Query().Include(ur => ur.Role).Load();
                }
            }

            // Lưu thông tin user vào session
            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("FullName", user.FullName);

            // Lưu roles vào session
            var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
            if (string.Equals(user.Username, "SupAdmin", StringComparison.OrdinalIgnoreCase) && !roles.Contains("SuperAdmin"))
            {
                roles.Add("SuperAdmin");
            }
            HttpContext.Session.SetString("Roles", string.Join(",", roles));

            // Cập nhật last login
            user.LastLoginAt = DateTime.Now;
            await _dbContext.SaveChangesAsync();

            TempData["Success"] = $"Chào mừng {user.FullName}!";
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Dashboard", "Admin");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User model, string confirmPassword)
        {
            if (model.PasswordHash != confirmPassword)
            {
                ModelState.AddModelError(string.Empty, "Mật khẩu xác nhận không khớp");
                return View(model);
            }

            // Kiểm tra username đã tồn tại
            if (await _dbContext.Users.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại");
                return View(model);
            }

            // Kiểm tra email đã tồn tại
            if (await _dbContext.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại");
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Hash password
            model.PasswordHash = HashPassword(model.PasswordHash);
            model.CreatedAt = DateTime.Now;

            _dbContext.Users.Add(model);
            await _dbContext.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "Đã đăng xuất thành công";
            return RedirectToAction("Login");
        }

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private bool VerifyPassword(string password, string hash)
        {
            var hashedPassword = HashPassword(password);
            return hashedPassword == hash;
        }
    }
}
