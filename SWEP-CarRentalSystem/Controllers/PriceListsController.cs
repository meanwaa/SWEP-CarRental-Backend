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
    public class PriceListsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public PriceListsController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet("current")]
        public async Task<IActionResult> GetCurrentPrices()
        {
            var currentDate = DateTime.Now;

            var currentPrices = await _context.PriceLists
                .Include(p => p.VehicleType)
                .Where(p => !p.IsDeleted &&
                           p.EffectiveFrom <= currentDate &&
                           (p.EffectiveTo == null || p.EffectiveTo >= currentDate))
                .OrderBy(p => p.VehicleType.Name)
                .Select(p => new
                {
                    p.PriceListId,
                    p.VehicleTypeId,
                    VehicleTypeCode = p.VehicleType.Code,
                    VehicleTypeName = p.VehicleType.Name,
                    VehicleCapacity = p.VehicleType.Capacity,
                    p.PricePerDay,
                    p.Currency,
                    p.EffectiveFrom,
                    p.EffectiveTo
                })
                .ToListAsync();

            return Ok(currentPrices);
        }


        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var priceLists = await _context.PriceLists
                .Include(p => p.VehicleType)
                .Where(p => !p.IsDeleted)
                .OrderByDescending(p => p.EffectiveFrom)
                .Select(p => new
                {
                    p.PriceListId,
                    p.VehicleTypeId,
                    VehicleTypeCode = p.VehicleType.Code,
                    VehicleTypeName = p.VehicleType.Name,
                    p.PricePerDay,
                    p.Currency,
                    p.EffectiveFrom,
                    p.EffectiveTo,
                    IsActive = p.EffectiveFrom <= DateTime.Now &&
                              (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now)
                })
                .ToListAsync();

            return Ok(priceLists);
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var priceList = await _context.PriceLists
                .Include(p => p.VehicleType)
                .Where(p => p.PriceListId == id && !p.IsDeleted)
                .Select(p => new
                {
                    p.PriceListId,
                    p.VehicleTypeId,
                    VehicleTypeCode = p.VehicleType.Code,
                    VehicleTypeName = p.VehicleType.Name,
                    VehicleCapacity = p.VehicleType.Capacity,
                    p.PricePerDay,
                    p.Currency,
                    p.EffectiveFrom,
                    p.EffectiveTo,
                    IsActive = p.EffectiveFrom <= DateTime.Now &&
                              (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now)
                })
                .FirstOrDefaultAsync();

            if (priceList == null)
                return NotFound(new { message = "Không tìm thấy bảng giá" });

            return Ok(priceList);
        }


        [HttpGet("vehicletype/{vehicleTypeId}/history")]
        public async Task<IActionResult> GetPriceHistory(int vehicleTypeId)
        {
            var vehicleType = await _context.VehicleTypes
                .FirstOrDefaultAsync(vt => vt.VehicleTypeId == vehicleTypeId && !vt.IsDeleted);

            if (vehicleType == null)
                return NotFound(new { message = "Không tìm thấy loại xe" });

            var priceHistory = await _context.PriceLists
                .Where(p => p.VehicleTypeId == vehicleTypeId && !p.IsDeleted)
                .OrderByDescending(p => p.EffectiveFrom)
                .Select(p => new
                {
                    p.PriceListId,
                    p.PricePerDay,
                    p.Currency,
                    p.EffectiveFrom,
                    p.EffectiveTo,
                    IsActive = p.EffectiveFrom <= DateTime.Now &&
                              (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now)
                })
                .ToListAsync();

            return Ok(new
            {
                VehicleTypeId = vehicleType.VehicleTypeId,
                VehicleTypeCode = vehicleType.Code,
                VehicleTypeName = vehicleType.Name,
                PriceHistory = priceHistory
            });
        }


        [HttpGet("vehicletype/{vehicleTypeId}/current")]
        public async Task<IActionResult> GetCurrentPriceByVehicleType(int vehicleTypeId)
        {
            var currentDate = DateTime.Now;

            var currentPrice = await _context.PriceLists
                .Include(p => p.VehicleType)
                .Where(p => p.VehicleTypeId == vehicleTypeId &&
                           !p.IsDeleted &&
                           p.EffectiveFrom <= currentDate &&
                           (p.EffectiveTo == null || p.EffectiveTo >= currentDate))
                .OrderByDescending(p => p.EffectiveFrom)
                .Select(p => new
                {
                    p.PriceListId,
                    p.VehicleTypeId,
                    VehicleTypeCode = p.VehicleType.Code,
                    VehicleTypeName = p.VehicleType.Name,
                    p.PricePerDay,
                    p.Currency,
                    p.EffectiveFrom,
                    p.EffectiveTo
                })
                .FirstOrDefaultAsync();

            if (currentPrice == null)
                return NotFound(new { message = "Không tìm thấy giá hiện tại cho loại xe này" });

            return Ok(currentPrice);
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(PriceListDto dto)
        {
            var vehicleType = await _context.VehicleTypes
                .FirstOrDefaultAsync(vt => vt.VehicleTypeId == dto.VehicleTypeId && !vt.IsDeleted);

            if (vehicleType == null)
                return NotFound(new { message = "Không tìm thấy loại xe" });

            if (dto.EffectiveFrom < DateTime.Now.Date)
                return BadRequest(new { message = "Ngày hiệu lực không thể là quá khứ" });

            if (dto.EffectiveTo.HasValue && dto.EffectiveTo.Value <= dto.EffectiveFrom)
                return BadRequest(new { message = "Ngày kết thúc phải sau ngày bắt đầu" });

            var overlappingPrice = await _context.PriceLists
                .Where(p => p.VehicleTypeId == dto.VehicleTypeId &&
                           !p.IsDeleted &&
                           p.EffectiveFrom < (dto.EffectiveTo ?? DateTime.MaxValue) &&
                           (p.EffectiveTo == null || p.EffectiveTo > dto.EffectiveFrom))
                .FirstOrDefaultAsync();

            if (overlappingPrice != null)
                return BadRequest(new
                {
                    message = "Đã tồn tại bảng giá trong khoảng thời gian này",
                    existingPrice = new
                    {
                        overlappingPrice.PriceListId,
                        overlappingPrice.EffectiveFrom,
                        overlappingPrice.EffectiveTo
                    }
                });

            var priceList = new PriceList
            {
                VehicleTypeId = dto.VehicleTypeId,
                PricePerDay = dto.PricePerDay,
                Currency = dto.Currency ?? "VND",
                EffectiveFrom = dto.EffectiveFrom,
                EffectiveTo = dto.EffectiveTo,
                IsDeleted = false
            };

            _context.PriceLists.Add(priceList);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = priceList.PriceListId }, new
            {
                message = "Thêm bảng giá thành công",
                priceList
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, PriceListDto dto)
        {
            var priceList = await _context.PriceLists.FindAsync(id);

            if (priceList == null || priceList.IsDeleted)
                return NotFound(new { message = "Không tìm thấy bảng giá" });

            var isUsedInContract = await _context.RentalContractDetails
                .AnyAsync(rcd => rcd.VehicleTypeId == priceList.VehicleTypeId &&
                                rcd.PricePerDay == priceList.PricePerDay);

            if (isUsedInContract)
                return BadRequest(new
                {
                    message = "Không thể sửa bảng giá đã được sử dụng trong hợp đồng. Vui lòng tạo bảng giá mới."
                });

            if (dto.EffectiveTo.HasValue && dto.EffectiveTo.Value <= dto.EffectiveFrom)
                return BadRequest(new { message = "Ngày kết thúc phải sau ngày bắt đầu" });

            var overlappingPrice = await _context.PriceLists
                .Where(p => p.VehicleTypeId == dto.VehicleTypeId &&
                           p.PriceListId != id &&
                           !p.IsDeleted &&
                           p.EffectiveFrom < (dto.EffectiveTo ?? DateTime.MaxValue) &&
                           (p.EffectiveTo == null || p.EffectiveTo > dto.EffectiveFrom))
                .FirstOrDefaultAsync();

            if (overlappingPrice != null)
                return BadRequest(new { message = "Thời gian hiệu lực bị trùng với bảng giá khác" });

            priceList.VehicleTypeId = dto.VehicleTypeId;
            priceList.PricePerDay = dto.PricePerDay;
            priceList.Currency = dto.Currency ?? "VND";
            priceList.EffectiveFrom = dto.EffectiveFrom;
            priceList.EffectiveTo = dto.EffectiveTo;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Cập nhật bảng giá thành công",
                priceList
            });
        }


        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var priceList = await _context.PriceLists.FindAsync(id);

            if (priceList == null)
                return NotFound(new { message = "Không tìm thấy bảng giá" });

            var isUsedInContract = await _context.RentalContractDetails
                .AnyAsync(rcd => rcd.VehicleTypeId == priceList.VehicleTypeId &&
                                rcd.PricePerDay == priceList.PricePerDay);

            if (isUsedInContract)
                return BadRequest(new
                {
                    message = "Không thể xóa bảng giá đã được sử dụng trong hợp đồng"
                });

            priceList.IsDeleted = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Xóa bảng giá thành công" });
        }


        [HttpPut("{id}/expire")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExpirePrice(int id)
        {
            var priceList = await _context.PriceLists.FindAsync(id);

            if (priceList == null || priceList.IsDeleted)
                return NotFound(new { message = "Không tìm thấy bảng giá" });

            if (priceList.EffectiveTo.HasValue && priceList.EffectiveTo < DateTime.Now)
                return BadRequest(new { message = "Bảng giá này đã hết hiệu lực" });

            priceList.EffectiveTo = DateTime.Now.Date.AddDays(-1); // Kết thúc từ hôm qua
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Đã kết thúc hiệu lực bảng giá",
                priceList
            });
        }
    }
}