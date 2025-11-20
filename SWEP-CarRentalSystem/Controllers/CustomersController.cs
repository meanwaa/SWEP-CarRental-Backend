using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;
using SWEP_CarRentalSystem.DTOs;
using SWEP_CarRentalSystem.Models;
using SWEP_CarRentalSystem.Helpers;

namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public CustomersController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var customers = await _context.Customers
                .Include(c => c.User)
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.IdNumber,
                    c.Address,
                    c.Phone,
                    c.Email,
                    c.Organization,
                    c.CreatedAt,
                    Username = c.User != null ? c.User.Username : null
                })
                .ToListAsync();

            return Ok(customers);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var customer = await _context.Customers
                .Include(c => c.User)
                .Where(c => c.CustomerId == id && !c.IsDeleted)
                .FirstOrDefaultAsync();

            if (customer == null)
                return NotFound(new { message = "Không tìm thấy khách hàng" });

            if (currentRole == "User" && customer.UserId != currentUserId)
                return Forbid();

            return Ok(new
            {
                customer.CustomerId,
                customer.FullName,
                customer.IdNumber,
                customer.Address,
                customer.Phone,
                customer.Email,
                customer.Organization,
                customer.CreatedAt,
                customer.UserId,
                Username = customer.User != null ? customer.User.Username : null
            });
        }


        [HttpGet("my-profile")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetMyProfile()
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);

            var customer = await _context.Customers
                .Where(c => c.UserId == currentUserId && !c.IsDeleted)
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.IdNumber,
                    c.Address,
                    c.Phone,
                    c.Email,
                    c.Organization,
                    c.AvatarUrl,
                    c.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (customer == null)
                return NotFound(new { message = "Không tìm thấy thông tin khách hàng" });

            return Ok(customer);
        }


        [HttpGet("user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var customer = await _context.Customers
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.IdNumber,
                    c.Address,
                    c.Phone,
                    c.Email,
                    c.Organization,
                    c.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (customer == null)
                return NotFound(new { message = "Không tìm thấy thông tin khách hàng" });

            return Ok(customer);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(CustomerDto dto)
        {
            if (!string.IsNullOrEmpty(dto.Email))
            {
                var existingCustomer = await _context.Customers
                    .AnyAsync(c => c.Email == dto.Email && !c.IsDeleted);

                if (existingCustomer)
                    return BadRequest(new { message = "Email đã được sử dụng" });
            }

            if (!string.IsNullOrEmpty(dto.IdNumber))
            {
                var existingId = await _context.Customers
                    .AnyAsync(c => c.IdNumber == dto.IdNumber && !c.IsDeleted);

                if (existingId)
                    return BadRequest(new { message = "Số CMND/CCCD đã được sử dụng" });
            }

            var customer = new Customer
            {
                FullName = dto.FullName,
                IdNumber = dto.IdNumber,
                Address = dto.Address,
                Phone = dto.Phone,
                Email = dto.Email,
                Organization = dto.Organization,
                CreatedAt = DateTime.Now,
                IsDeleted = false,
                UserId = null
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = customer.CustomerId }, new
            {
                message = "Tạo khách hàng thành công",
                customerId = customer.CustomerId,
                customer
            });
        }


        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CustomerDto dto)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var customer = await _context.Customers.FindAsync(id);

            if (customer == null || customer.IsDeleted)
                return NotFound(new { message = "Không tìm thấy khách hàng" });


            if (currentRole == "User" && customer.UserId != currentUserId)
                return Forbid();

            if (!string.IsNullOrEmpty(dto.Email) && dto.Email != customer.Email)
            {
                var existingEmail = await _context.Customers
                    .AnyAsync(c => c.Email == dto.Email && c.CustomerId != id && !c.IsDeleted);

                if (existingEmail)
                    return BadRequest(new { message = "Email đã được sử dụng" });
            }


            if (!string.IsNullOrEmpty(dto.IdNumber) && dto.IdNumber != customer.IdNumber)
            {
                var existingId = await _context.Customers
                    .AnyAsync(c => c.IdNumber == dto.IdNumber && c.CustomerId != id && !c.IsDeleted);

                if (existingId)
                    return BadRequest(new { message = "Số CMND/CCCD đã được sử dụng" });
            }

            customer.FullName = dto.FullName;
            customer.IdNumber = dto.IdNumber;
            customer.Address = dto.Address;
            customer.Phone = dto.Phone;
            customer.Email = dto.Email;
            customer.Organization = dto.Organization;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Cập nhật thông tin thành công",
                customer
            });
        }


        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _context.Customers.FindAsync(id);

            if (customer == null)
                return NotFound(new { message = "Không tìm thấy khách hàng" });

            var hasActiveContracts = await _context.RentalContracts
                .AnyAsync(rc => rc.CustomerId == id && rc.ContractStatus == "Active");

            if (hasActiveContracts)
                return BadRequest(new { message = "Không thể xóa khách hàng đang có hợp đồng thuê xe" });

            customer.IsDeleted = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Xóa khách hàng thành công" });
        }

        [HttpGet("{id}/bookings")]
        public async Task<IActionResult> GetBookingHistory(int id)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { message = "Không tìm thấy khách hàng" });

            if (currentRole == "User" && customer.UserId != currentUserId)
                return Forbid();

            var bookings = await _context.Bookings
                .Include(b => b.VehicleType)
                .Where(b => b.CustomerId == id)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.BookingId,
                    b.VehicleTypeId,
                    VehicleTypeName = b.VehicleType.Name,
                    b.Quantity,
                    b.DesiredFrom,
                    b.DesiredTo,
                    b.BookingStatus,
                    b.ExpectedAvailableDate,
                    b.CreatedAt
                })
                .ToListAsync();

            return Ok(bookings);
        }


        [HttpGet("my-bookings")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetMyBookings()
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var allCustomers = await _context.Customers.ToListAsync();
            Console.WriteLine($"Total customers: {allCustomers.Count}");

            var matchingCustomers = allCustomers.Where(c => c.UserId == currentUserId).ToList();
            Console.WriteLine($"Customers with UserId={currentUserId}: {matchingCustomers.Count}");

            foreach (var c in matchingCustomers)
            {
                Console.WriteLine($"  - CustomerId: {c.CustomerId}, UserId: {c.UserId}, IsDeleted: {c.IsDeleted}, Name: {c.FullName}");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == currentUserId && !c.IsDeleted);

            if (customer == null)
            {
                Console.WriteLine(" Customer NOT FOUND after filter!");
                return NotFound(new { message = "Không tìm thấy thông tin khách hàng" });
            }

            Console.WriteLine($"Customer FOUND: {customer.CustomerId}");

            var bookings = await _context.Bookings
                .Include(b => b.VehicleType)
                .Where(b => b.CustomerId == customer.CustomerId)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.BookingId,
                    b.VehicleTypeId,
                    VehicleTypeName = b.VehicleType.Name,
                    b.Quantity,
                    b.DesiredFrom,
                    b.DesiredTo,
                    b.BookingStatus,
                    b.ExpectedAvailableDate,
                    b.CreatedAt
                })
                .ToListAsync();

            return Ok(bookings);
        }


        [HttpGet("{id}/contracts")]
        public async Task<IActionResult> GetContractHistory(int id)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { message = "Không tìm thấy khách hàng" });

            if (currentRole == "User" && customer.UserId != currentUserId)
                return Forbid();

            var contracts = await _context.RentalContracts
                .Where(rc => rc.CustomerId == id)
                .OrderByDescending(rc => rc.CreatedAt)
                .Select(rc => new
                {
                    rc.ContractId,
                    rc.ContractNumber,
                    rc.StartDate,
                    rc.EndDate,
                    rc.TotalAmount,
                    rc.ContractStatus,
                    rc.CreatedAt
                })
                .ToListAsync();

            return Ok(contracts);
        }


        [HttpGet("my-contracts")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetMyContracts()
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == currentUserId && !c.IsDeleted);

            if (customer == null)
                return NotFound(new { message = "Không tìm thấy thông tin khách hàng" });

            var contracts = await _context.RentalContracts
                .Where(rc => rc.CustomerId == customer.CustomerId)
                .OrderByDescending(rc => rc.CreatedAt)
                .Select(rc => new
                {
                    rc.ContractId,
                    rc.ContractNumber,
                    rc.StartDate,
                    rc.EndDate,
                    rc.TotalAmount,
                    rc.DepositAmount,
                    rc.ContractStatus,
                    rc.PickupLocation,
                    rc.ReturnLocation,
                    rc.CreatedAt
                })
                .ToListAsync();

            return Ok(contracts);
        }


        [HttpGet("search")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Search([FromQuery] string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest(new { message = "Vui lòng nhập từ khóa tìm kiếm" });

            var customers = await _context.Customers
                .Where(c => !c.IsDeleted &&
                    (c.FullName.Contains(keyword) ||
                     c.Phone.Contains(keyword) ||
                     c.Email.Contains(keyword) ||
                     c.IdNumber.Contains(keyword)))
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.Phone,
                    c.Email,
                    c.IdNumber,
                    c.Organization
                })
                .ToListAsync();

            return Ok(customers);
        }

        [HttpPost("upload-avatar")]
        [Authorize]
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn file ảnh" });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Chỉ chấp nhận file ảnh (.jpg, .png, .gif)" });

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "Dung lượng ảnh không được quá 5MB" });

            try
            {
                var userId = JwtTokenHelper.GetUserIdFromToken(User);
                var customer = await _context.Customers.FirstOrDefaultAsync(c => c.UserId == userId);

                if (customer == null)
                    return NotFound(new { message = "Không tìm thấy thông tin khách hàng" });

                var fileName = $"{userId}_{Guid.NewGuid()}{extension}";
                var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");

                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                if (!string.IsNullOrEmpty(customer.AvatarUrl))
                {
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", customer.AvatarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }

                var relativePath = $"/uploads/avatars/{fileName}";
                customer.AvatarUrl = relativePath;
                await _context.SaveChangesAsync();

                var baseUrl = $"{this.Request.Scheme}://{this.Request.Host}{this.Request.PathBase}";
                return Ok(new { message = "Cập nhật ảnh đại diện thành công", avatarUrl = baseUrl + relativePath });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi server khi upload ảnh", error = ex.Message });
            }
        }
    }
}