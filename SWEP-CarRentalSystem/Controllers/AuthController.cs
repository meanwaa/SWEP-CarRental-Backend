using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;
using SWEP_CarRentalSystem.DTOs;
using SWEP_CarRentalSystem.Helpers;
using SWEP_CarRentalSystem.Models;
using System.Security.Cryptography;
using System;
namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly CarRentalDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(CarRentalDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            try
            {
                if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                    return BadRequest(new { message = "Username đã tồn tại" });

                if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                    return BadRequest(new { message = "Email đã được sử dụng" });

                var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

                var verificationToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

                var user = new User
                {
                    Username = dto.Username,
                    PasswordHash = passwordHash,
                    FullName = dto.FullName,
                    Email = dto.Email,
                    Phone = dto.Phone,
                    RoleId = 2,
                    CreatedDate = DateTime.Now,
                    IsActive = false,
                    IsDeleted = false,
                    VerificationToken = verificationToken
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var customer = new Customer
                {
                    FullName = dto.FullName,
                    Email = dto.Email,
                    IdNumber = "N/A",
                    Address = "N/A",
                    Phone = dto.Phone,
                    Organization = "N/A",
                    UserId = user.UserId,
                    CreatedAt = DateTime.Now,
                    IsDeleted = false
                };

                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                var verifyLink = $"http://localhost:3000/verify-email?token={verificationToken}";
                var emailBody = $@"
                    <h3>Chào mừng đến với SWEP Car Rental!</h3>
                    <p>Cảm ơn bạn đã đăng ký tài khoản.</p>
                    <p>Vui lòng nhấn vào link dưới đây để kích hoạt tài khoản:</p>
                    <a href='{verifyLink}' style='background-color: #4318FF; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Kích hoạt tài khoản</a>
                    <p>Nếu bạn không đăng ký, vui lòng bỏ qua email này.</p>";

                var emailService = new EmailService(); // Hoặc inject vào constructor
                _ = Task.Run(() => emailService.SendEmailAsync(dto.Email, "Xác thực tài khoản", emailBody));

                return Ok(new
                {
                    message = "Đăng ký thành công! Vui lòng kiểm tra email để kích hoạt tài khoản.",
                    userId = user.UserId,
                    customerId = customer.CustomerId
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Registration Error: {ex.Message}");
                Console.WriteLine($"Inner Exception: {ex.InnerException?.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");

                return StatusCode(500, new
                {
                    message = "Đăng ký thất bại",
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] string token)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.VerificationToken == token);

            if (user == null)
                return BadRequest(new { message = "Mã xác thực không hợp lệ." });

            if (user.IsActive)
                return BadRequest(new { message = "Tài khoản đã được kích hoạt trước đó." });

            user.IsActive = true;
            user.VerificationToken = null; 
            await _context.SaveChangesAsync();

            return Ok(new { message = "Kích hoạt tài khoản thành công! Bạn có thể đăng nhập ngay bây giờ." });
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Username == dto.Username && !u.IsDeleted);

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không đúng" });

            if (!user.IsActive)
                return Unauthorized(new { message = "Tài khoản đã bị khóa" });

            int? customerId = null;
            if (user.Role.RoleName == "User")
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.UserId == user.UserId && !c.IsDeleted);
                customerId = customer?.CustomerId;
            }

            var token = JwtTokenHelper.GenerateJwtToken(user, _configuration);

            return Ok(new
            {
                userId = user.UserId,
                customerId = customerId,
                username = user.Username,
                fullName = user.FullName,
                email = user.Email,
                role = user.Role.RoleName,
                token = token
            });
        }

        [HttpPost("change-password")]
        [Authorize] 
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            var userId = JwtTokenHelper.GetUserIdFromToken(User);
            var user = await _context.Users.FindAsync(userId);

            if (user == null) return NotFound(new { message = "Không tìm thấy người dùng" });

            if (!BCrypt.Net.BCrypt.Verify(dto.OldPassword, user.PasswordHash))
            {
                return BadRequest(new { message = "Mật khẩu cũ không chính xác" });
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đổi mật khẩu thành công" });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email && !u.IsDeleted);
            if (user == null)
            {
                return Ok(new { message = "Nếu email tồn tại, hướng dẫn sẽ được gửi." });
            }

            var resetToken = JwtTokenHelper.GenerateResetToken(user, _configuration);

            var resetLink = $"http://localhost:3000/reset-password?email={dto.Email}&token={resetToken}";

            var emailBody = $@"
                <h3>Yêu cầu đặt lại mật khẩu</h3>
                <p>Nhấn vào link dưới đây để đặt lại mật khẩu (Hết hạn sau 5 phút):</p>
                <a href='{resetLink}'>Đặt lại mật khẩu</a>";

            var emailService = new EmailService();
            _ = Task.Run(() => emailService.SendEmailAsync(user.Email, "Đặt lại mật khẩu", emailBody));

            return Ok(new { message = "Email hướng dẫn đã được gửi." });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            var principal = JwtTokenHelper.ValidateToken(dto.Token, _configuration);

            if (principal == null)
            {
                return BadRequest(new { message = "Link không hợp lệ hoặc đã hết hạn." });
            }

            var tokenEmail = principal.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
            var tokenPurpose = principal.Claims.FirstOrDefault(c => c.Type == "purpose")?.Value;

            if (tokenEmail != dto.Email || tokenPurpose != "reset_password")
            {
                return BadRequest(new { message = "Token không khớp với email." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email && !u.IsDeleted);
            if (user == null) return BadRequest(new { message = "Người dùng không tồn tại" });

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

            await _context.SaveChangesAsync();

            return Ok(new { message = "Đặt lại mật khẩu thành công." });
        }

        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerificationEmail([FromBody] string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                return Ok(new { message = "Nếu email tồn tại và chưa kích hoạt, email xác thực mới đã được gửi." });
            }

            if (user.IsActive)
            {
                return BadRequest(new { message = "Tài khoản này đã được kích hoạt rồi." });
            }
            var verificationToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
            user.VerificationToken = verificationToken;

            await _context.SaveChangesAsync();

            var verifyLink = $"http://localhost:3000/verify-email?token={verificationToken}";
            var emailBody = $@"
                <h3>Yêu cầu gửi lại mã kích hoạt</h3>
                <p>Bạn đã yêu cầu gửi lại email kích hoạt cho tài khoản SWEP Car Rental.</p>
                <p>Vui lòng nhấn vào link dưới đây để kích hoạt tài khoản:</p>
                <a href='{verifyLink}' style='background-color: #4318FF; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Kích hoạt tài khoản</a>";

            var emailService = new EmailService();
            _ = Task.Run(() => emailService.SendEmailAsync(user.Email, "Kích hoạt tài khoản (Gửi lại)", emailBody));

            return Ok(new { message = "Email xác thực mới đã được gửi. Vui lòng kiểm tra hộp thư." });
        }
    }
}