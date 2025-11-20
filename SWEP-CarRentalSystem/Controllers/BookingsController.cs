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
    public class BookingsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public BookingsController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateBooking(BookingDto dto)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            if (currentRole == "User")
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.UserId == currentUserId && !c.IsDeleted);

                if (customer == null)
                    return BadRequest(new { message = "Không tìm thấy thông tin khách hàng" });

                dto.CustomerId = customer.CustomerId;
            }

            if (dto.DesiredFrom >= dto.DesiredTo)
                return BadRequest(new { message = "Ngày trả xe phải sau ngày nhận xe" });

            if (dto.DesiredFrom < DateTime.Now)
                return BadRequest(new { message = "Ngày nhận xe không thể là quá khứ" });

            var priceList = await _context.PriceLists
                .FirstOrDefaultAsync(p =>
                    p.VehicleTypeId == dto.VehicleTypeId
                    && !p.IsDeleted
                    && p.EffectiveFrom <= DateTime.Now
                    && (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now));

            if (priceList == null)
                return BadRequest(new { message = "Loại xe này chưa có bảng giá hiệu lực" });

            var rentedVehicleIds = await _context.RentalContractDetails
                .Include(rcd => rcd.RentalContract)
                .Where(rcd =>
                    rcd.VehicleTypeId == dto.VehicleTypeId
                    && rcd.RentalContract.ContractStatus == "Active"
                    && rcd.RentalContract.StartDate < dto.DesiredTo
                    && rcd.RentalContract.EndDate > dto.DesiredFrom)
                .Select(rcd => rcd.VehicleId)
                .Distinct()
                .ToListAsync();

            var query = _context.Vehicles.AsQueryable();

            query = query.Where(v =>
                v.VehicleTypeId == dto.VehicleTypeId
                && !v.IsDeleted
                && v.Status != "Maintenance"
                && !rentedVehicleIds.Contains(v.VehicleId));

            if (!string.IsNullOrEmpty(dto.Brand))
            {
                query = query.Where(v => v.Brand == dto.Brand);
            }
            if (!string.IsNullOrEmpty(dto.Model))
            {
                query = query.Where(v => v.Model == dto.Model);
            }

            var availableCount = await query.CountAsync();

            var booking = new Booking
            {
                CustomerId = dto.CustomerId,
                VehicleTypeId = dto.VehicleTypeId,
                Quantity = dto.Quantity,
                DesiredFrom = dto.DesiredFrom,
                DesiredTo = dto.DesiredTo,
                ContactPhone = dto.ContactPhone,
                Notes = dto.Notes,
                Brand = dto.Brand,
                Model = dto.Model,

                BookingStatus = availableCount >= dto.Quantity ? "Pending" : "Waiting",
                CreatedAt = DateTime.Now
            };

            if (availableCount < dto.Quantity)
            {
                booking.ExpectedAvailableDate = await FindNextAvailableDate(
                    dto.VehicleTypeId,
                    dto.Quantity,
                    dto.DesiredTo
                );
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var message = availableCount >= dto.Quantity
                ? $"Yêu cầu đặt xe #{booking.BookingId} thành công."
                : $"Hiện không đủ xe {dto.Brand} {dto.Model}. Dự kiến có xe vào {booking.ExpectedAvailableDate:dd/MM/yyyy}.";

            var notification = new Notification
            {
                TargetBookingId = booking.BookingId,
                TargetCustomerId = booking.CustomerId,
                Message = message,
                CreatedAt = DateTime.Now,
                Sent = false,
                IsDeleted = false
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBooking), new { id = booking.BookingId }, new
            {
                booking,
                message,
                availableNow = availableCount >= dto.Quantity
            });
        }

        private async Task<DateTime> FindNextAvailableDate(int vehicleTypeId, int quantity, DateTime fromDate)
        {
            var checkDate = fromDate.Date.AddDays(1);
            var maxCheckDate = fromDate.AddDays(90);

            var totalVehicles = await _context.Vehicles
                .CountAsync(v => v.VehicleTypeId == vehicleTypeId && !v.IsDeleted && v.Status == "Available");

            while (checkDate < maxCheckDate)
            {
                var rentedCount = await _context.RentalContractDetails
                    .Include(rcd => rcd.RentalContract)
                    .Where(rcd =>
                        rcd.VehicleTypeId == vehicleTypeId
                        && rcd.RentalContract.ContractStatus == "Active"
                        && rcd.RentalContract.StartDate <= checkDate
                        && rcd.RentalContract.EndDate > checkDate)
                    .SumAsync(rcd => rcd.Quantity);

                if ((totalVehicles - rentedCount) >= quantity) return checkDate;
                checkDate = checkDate.AddDays(1);
            }
            return checkDate;
        }

        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetMyBookings()
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);

            var bookings = await _context.Bookings
                .Include(b => b.VehicleType)
                .Where(b => b.Customer.UserId == currentUserId)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.BookingId,
                    b.VehicleTypeId,
                    VehicleTypeName = b.VehicleType.Name,
                    b.Brand,
                    b.Model,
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

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllBookings()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Customer)
                .Include(b => b.VehicleType)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.BookingId,
                    b.CustomerId,
                    CustomerName = b.Customer.FullName,
                    CustomerPhone = b.Customer.Phone,
                    b.VehicleTypeId,
                    VehicleTypeName = b.VehicleType.Name,
                    b.Brand,
                    b.Model,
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

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBooking(int id)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var query = _context.Bookings
        .Include(b => b.Customer)
        .Include(b => b.VehicleType)
        .Where(b => b.BookingId == id);

            if (currentRole == "User")
            {
                query = query.Where(b => b.Customer.UserId == currentUserId);
            }

            var booking = await query.FirstOrDefaultAsync();

            if (booking == null)
                return NotFound(new { message = "Không tìm thấy booking" });

            return Ok(booking);
        }

        [HttpGet("customer/{customerId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetByCustomer(int customerId)
        {
            var bookings = await _context.Bookings
              .Include(b => b.VehicleType)
              .Where(b => b.CustomerId == customerId)
              .OrderByDescending(b => b.CreatedAt)
              .ToListAsync();

            return Ok(bookings);
        }

        [HttpPut("{id}/confirm")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ConfirmBooking(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null || booking.BookingStatus != "Pending")
                return BadRequest(new { message = "Không thể xác nhận booking này" });

            booking.BookingStatus = "Confirmed";
            await _context.SaveChangesAsync();

            return Ok(booking);
        }


        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
            var currentRole = JwtTokenHelper.GetUserRoleFromToken(User);

            var booking = await _context.Bookings
              .Include(b => b.Customer)
              .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound(new { message = "Không tìm thấy booking" });
            if (currentRole == "User" && booking.Customer.UserId != currentUserId)
                return Forbid();

            booking.BookingStatus = "Cancelled";
            await _context.SaveChangesAsync();

            return Ok(booking);
        }
    }
}