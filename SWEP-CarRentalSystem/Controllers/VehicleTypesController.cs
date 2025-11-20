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
    public class VehicleTypesController : ControllerBase

    {
        private readonly CarRentalDbContext _context;
        public VehicleTypesController(CarRentalDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var vehicleTypes = await _context.VehicleTypes
                .Where(vt => !vt.IsDeleted)
                .ToListAsync();
            return Ok(vehicleTypes);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var vehicleType = await _context.VehicleTypes
                .FirstOrDefaultAsync(vt => vt.VehicleTypeId == id && !vt.IsDeleted);

            if (vehicleType == null)
                return NotFound();

            return Ok(vehicleType);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(VehicleTypeDto dto)
        {
            var vehicleType = new VehicleType
            {
                Code = dto.Code,
                Name = dto.Name,
                Capacity = dto.Capacity,
                Description = dto.Description,
                CreatedAt = DateTime.Now,
                IsDeleted = false
            };

            _context.VehicleTypes.Add(vehicleType);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = vehicleType.VehicleTypeId }, vehicleType);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, VehicleTypeDto dto)
        {
            var vehicleType = await _context.VehicleTypes.FindAsync(id);
            if (vehicleType == null || vehicleType.IsDeleted)
                return NotFound();

            vehicleType.Code = dto.Code;
            vehicleType.Name = dto.Name;
            vehicleType.Capacity = dto.Capacity;
            vehicleType.Description = dto.Description;

            await _context.SaveChangesAsync();
            return Ok(vehicleType);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var vehicleType = await _context.VehicleTypes.FindAsync(id);
            if (vehicleType == null)
                return NotFound();

            vehicleType.IsDeleted = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
