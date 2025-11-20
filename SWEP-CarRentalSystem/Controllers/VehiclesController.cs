using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;
using SWEP_CarRentalSystem.DTOs;
using SWEP_CarRentalSystem.Models;

namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VehiclesController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public VehiclesController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet("availability")]
        public async Task<IActionResult> CheckAvailability(
            int vehicleTypeId,
            DateTime from,
            DateTime to,
            int quantity)
        {
            var priceList = await _context.PriceLists
                .FirstOrDefaultAsync(p =>
                    p.VehicleTypeId == vehicleTypeId
                    && !p.IsDeleted
                    && p.EffectiveFrom <= DateTime.Now
                    && (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now));

            if (priceList == null)
            {
                return Ok(new
                {
                    available = false,
                    message = "Không có loại xe này trong bảng báo giá",
                    vehicleTypeId = vehicleTypeId
                });
            }

            var rentedVehicleIds = await _context.RentalContractDetails
                .Include(rcd => rcd.RentalContract)
                .Where(rcd =>
                    rcd.VehicleTypeId == vehicleTypeId
                    && rcd.RentalContract.ContractStatus == "Active"
                    && rcd.RentalContract.StartDate < to
                    && rcd.RentalContract.EndDate > from)
                .Select(rcd => rcd.VehicleId)
                .Distinct()
                .ToListAsync();

            var availableVehicles = await _context.Vehicles
                .Where(v =>
                    v.VehicleTypeId == vehicleTypeId
                    && v.Status == "Available"
                    && !v.IsDeleted
                    && !rentedVehicleIds.Contains(v.VehicleId))
                .ToListAsync();

            if (availableVehicles.Count >= quantity)
            {
                return Ok(new
                {
                    available = true,
                    message = "Có đủ xe",
                    availableQuantity = availableVehicles.Count,
                    requestedQuantity = quantity,
                    pricePerDay = priceList.PricePerDay,
                    estimatedTotal = priceList.PricePerDay * (to - from).Days * quantity
                });
            }
            else
            {
                var nextAvailableDate = await FindNextAvailableDate(vehicleTypeId, quantity, to);

                return Ok(new
                {
                    available = false,
                    message = "Không đủ xe",
                    availableQuantity = availableVehicles.Count,
                    requestedQuantity = quantity,
                    nextAvailableDate = nextAvailableDate,
                    suggestion = $"Ngày gần nhất có thể có đủ xe: {nextAvailableDate:dd/MM/yyyy}"
                });
            }
        }

        private async Task<DateTime> FindNextAvailableDate(int vehicleTypeId, int quantity, DateTime fromDate)
        {
            var checkDate = fromDate.AddDays(1);
            var maxCheckDate = fromDate.AddDays(90); 

            while (checkDate < maxCheckDate)
            {
                var rentedCount = await _context.RentalContractDetails
                    .Include(rcd => rcd.RentalContract)
                    .Where(rcd =>
                        rcd.VehicleTypeId == vehicleTypeId
                        && rcd.RentalContract.ContractStatus == "Active"
                        && rcd.RentalContract.StartDate <= checkDate
                        && rcd.RentalContract.EndDate > checkDate)
                    .CountAsync();

                var totalVehicles = await _context.Vehicles
                    .CountAsync(v =>
                        v.VehicleTypeId == vehicleTypeId
                        && !v.IsDeleted);

                if (totalVehicles - rentedCount >= quantity)
                {
                    return checkDate;
                }

                checkDate = checkDate.AddDays(1);
            }

            return checkDate;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var vehicles = await _context.Vehicles
               .Include(v => v.VehicleType)
                    .Where(v => !v.IsDeleted)
                    .Select(v => new
                    {
                        v.VehicleId,
                        v.LicensePlate,
                        v.VehicleTypeId,
                        v.Brand,
                        v.Model,
                        v.Status,
                        v.CurrentMileage,
                        v.Notes,
                        v.ImageUrl, 
                        v.CreatedAt,
                        VehicleTypeName = v.VehicleType.Name,
                        VehicleTypeCapacity = v.VehicleType.Capacity
                    })
                    .OrderByDescending(v => v.CreatedAt)
                    .ToListAsync();
            return Ok(vehicles);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetById(int id)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Where(v => v.VehicleId == id && !v.IsDeleted)
                .FirstOrDefaultAsync();

            if (vehicle == null)
                return NotFound(new { message = "Không tìm thấy xe" });

            return Ok(vehicle);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(VehicleDto dto)
        {
            try
            {
                var existingVehicle = await _context.Vehicles
                    .AnyAsync(v => v.LicensePlate == dto.LicensePlate && !v.IsDeleted);

                if (existingVehicle)
                    return BadRequest(new { message = "Biển số xe đã tồn tại" });
                var vehicleType = await _context.VehicleTypes
                    .FirstOrDefaultAsync(vt => vt.VehicleTypeId == dto.VehicleTypeId && !vt.IsDeleted);

                if (vehicleType == null)
                    return NotFound(new { message = "Không tìm thấy loại xe" });

                var vehicle = new Vehicle
                {
                    LicensePlate = dto.LicensePlate,
                    VehicleTypeId = dto.VehicleTypeId,
                    Brand = dto.Brand,
                    Model = dto.Model,
                    Status = "Available",
                    CurrentMileage = dto.CurrentMileage,
                    Notes = dto.Notes,
                    CreatedAt = DateTime.Now,
                    IsDeleted = false
                };

                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Thêm xe thành công",
                    vehicle
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Lỗi server khi thêm xe",
                    error = ex.Message
                });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, VehicleDto dto)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(id);

                if (vehicle == null || vehicle.IsDeleted)
                    return NotFound(new { message = "Không tìm thấy xe" });

                if (dto.LicensePlate != vehicle.LicensePlate)
                {
                    var existingPlate = await _context.Vehicles
                        .AnyAsync(v => v.LicensePlate == dto.LicensePlate
                                    && v.VehicleId != id
                                    && !v.IsDeleted);

                    if (existingPlate)
                        return BadRequest(new { message = "Biển số xe đã tồn tại" });
                }
                var vehicleType = await _context.VehicleTypes
                    .FirstOrDefaultAsync(vt => vt.VehicleTypeId == dto.VehicleTypeId && !vt.IsDeleted);

                if (vehicleType == null)
                    return NotFound(new { message = "Không tìm thấy loại xe" });

                vehicle.LicensePlate = dto.LicensePlate;
                vehicle.VehicleTypeId = dto.VehicleTypeId;
                vehicle.Brand = dto.Brand;
                vehicle.Model = dto.Model;
                vehicle.CurrentMileage = dto.CurrentMileage;
                vehicle.Notes = dto.Notes;

                await _context.SaveChangesAsync();
                await _context.Entry(vehicle).Reference(v => v.VehicleType).LoadAsync();

                return Ok(new
                {
                    message = "Cập nhật xe thành công",
                    vehicle
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Lỗi server khi cập nhật xe",
                    error = ex.Message
                });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(id);

                if (vehicle == null)
                    return NotFound(new { message = "Không tìm thấy xe" });
                var isInActiveContract = await _context.RentalContractDetails
                    .Include(rcd => rcd.RentalContract)
                    .AnyAsync(rcd => rcd.VehicleId == id
                                  && rcd.RentalContract.ContractStatus == "Active");

                if (isInActiveContract)
                    return BadRequest(new { message = "Không thể xóa xe đang trong hợp đồng thuê" });
                var isInPendingBooking = await _context.Bookings
                    .AnyAsync(b => b.VehicleTypeId == vehicle.VehicleTypeId
                                && (b.BookingStatus == "Pending" || b.BookingStatus == "Confirmed"));

                if (isInPendingBooking)
                {
                    return BadRequest(new
                    {
                        message = "Có yêu cầu đặt xe đang chờ xử lý cho loại xe này. Vui lòng kiểm tra trước khi xóa."
                    });
                }
                vehicle.IsDeleted = true;
                vehicle.Status = "Deleted";
                await _context.SaveChangesAsync();

                return Ok(new { message = "Xóa xe thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Lỗi server khi xóa xe",
                    error = ex.Message
                });
            }
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(id);

                if (vehicle == null || vehicle.IsDeleted)
                    return NotFound(new { message = "Không tìm thấy xe" });
                var validStatuses = new[] { "Available", "Rented", "Maintenance" };
                if (!validStatuses.Contains(status))
                    return BadRequest(new { message = "Trạng thái không hợp lệ. Chỉ chấp nhận: Available, Rented, Maintenance" });

                vehicle.Status = status;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Cập nhật trạng thái xe thành công",
                    vehicle
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Lỗi server khi cập nhật trạng thái",
                    error = ex.Message
                });
            }
        }

        [HttpGet("type/{vehicleTypeId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetByType(int vehicleTypeId)
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Where(v => v.VehicleTypeId == vehicleTypeId && !v.IsDeleted)
                .ToListAsync();

            return Ok(vehicles);
        }
        [HttpGet("available")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAvailable()
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Where(v => v.Status == "Available" && !v.IsDeleted)
                .ToListAsync();

            return Ok(vehicles);
        }
        [HttpGet("available-by-type")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAvailableVehiclesByType(int vehicleTypeId, DateTime from,DateTime to)
        {
            try
            {
                var busyVehicleIds = await _context.RentalContractDetails
                    .Include(rcd => rcd.RentalContract)
                    .Where(rcd =>
                        rcd.VehicleTypeId == vehicleTypeId
                        && rcd.RentalContract.ContractStatus == "Active"
                        && rcd.RentalContract.StartDate < to
                        && rcd.RentalContract.EndDate > from)
                    .Select(rcd => rcd.VehicleId)
                    .Distinct()
                    .ToListAsync();
                var availableVehicles = await _context.Vehicles
                    .Include(v => v.VehicleType)
                    .Where(v =>
                        v.VehicleTypeId == vehicleTypeId
                        && !v.IsDeleted
                        && v.Status != "Maintenance"
                        && !busyVehicleIds.Contains(v.VehicleId))
                    .Select(v => new
                    {
                        v.VehicleId,
                        v.LicensePlate,
                        v.Brand,
                        v.Model,
                        v.Status,
                        v.CurrentMileage,
                        VehicleTypeName = v.VehicleType.Name,
                        VehicleTypeCapacity = v.VehicleType.Capacity,
                        ImageUrl = v.ImageUrl
                    })
                    .OrderBy(v => v.LicensePlate)
                    .ToListAsync();

                return Ok(new
                {
                    vehicleTypeId,
                    totalAvailable = availableVehicles.Count,
                    vehicles = availableVehicles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Lỗi khi lấy danh sách xe khả dụng",
                    error = ex.Message
                });
            }
        }

        [HttpPost("upload-image/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UploadVehicleImage(int id, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn ảnh" });
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Chỉ chấp nhận file ảnh (.jpg, .png, .gif, .webp)" });
            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "Dung lượng ảnh không được quá 5MB" });

            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null)
                return NotFound(new { message = "Không tìm thấy xe" });

            try
            {
                var fileName = $"vehicle_{id}_{Guid.NewGuid()}{extension}";
                var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "vehicles");

                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                var filePath = Path.Combine(uploadPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                if (!string.IsNullOrEmpty(vehicle.ImageUrl))
                {
                    var oldPath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        vehicle.ImageUrl.TrimStart('/')
                    );
                    if (System.IO.File.Exists(oldPath))
                    {
                        System.IO.File.Delete(oldPath);
                    }
                }
                var relativePath = $"/uploads/vehicles/{fileName}";
                vehicle.ImageUrl = relativePath;
                await _context.SaveChangesAsync();
                var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
                return Ok(new
                {
                    message = "Upload ảnh thành công",
                    imageUrl = baseUrl + relativePath
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi server", error = ex.Message });
            }
        }
        [HttpDelete("{id}/image")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteVehicleImage(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null)
                return NotFound(new { message = "Không tìm thấy xe" });

            if (string.IsNullOrEmpty(vehicle.ImageUrl))
                return BadRequest(new { message = "Xe chưa có ảnh" });

            try
            {
                var filePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    vehicle.ImageUrl.TrimStart('/')
                );

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
                vehicle.ImageUrl = null;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Xóa ảnh thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi server", error = ex.Message });
            }
        }
    }

}