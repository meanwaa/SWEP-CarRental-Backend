using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;
using SWEP_CarRentalSystem.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public ReportsController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard-stats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var today = DateTime.Now.Date;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            var totalRevenue = await _context.Payments.SumAsync(p => p.Amount);
            var monthRevenue = await _context.Payments
                .Where(p => p.PaymentDate >= startOfMonth)
                .SumAsync(p => p.Amount);
            var totalBookings = await _context.Bookings.CountAsync();
            var activeCars = await _context.Vehicles.CountAsync(v => v.Status == "Rented");
            return Ok(new
            {
                totalRevenue,
                monthRevenue,
                totalBookings,
                activeCars
            });
        }
        [HttpGet("revenue-chart")]
        public async Task<IActionResult> GetRevenueChart([FromQuery] int year)
        {
            if (year == 0) year = DateTime.Now.Year;
            var data = await _context.Payments
                .Where(p => p.PaymentDate.Year == year)
                .GroupBy(p => p.PaymentDate.Month)
                .Select(g => new { Month = g.Key, Total = g.Sum(p => p.Amount) })
                .ToListAsync();
            var result = new decimal[12];
            foreach (var item in data)
            {
                result[item.Month - 1] = item.Total;
            }

            return Ok(result);
        }

        [HttpGet("status-chart")]
        public async Task<IActionResult> GetStatusChart()
        {
            var data = await _context.Bookings
                .GroupBy(b => b.BookingStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            return Ok(data);
        }

        [HttpGet("top-cars")]
        public async Task<IActionResult> GetTopCars()
        {
            var data = await _context.RentalContractDetails
                .Include(d => d.Vehicle)
                .ThenInclude(v => v.VehicleType)
                .GroupBy(d => new { d.Vehicle.LicensePlate, d.Vehicle.Brand, d.Vehicle.Model })
                .Select(g => new
                {
                    Car = $"{g.Key.Brand} {g.Key.Model} ({g.Key.LicensePlate})",
                    Count = g.Count(),
                    TotalRevenue = g.Sum(x => x.PricePerDay * x.Days)
                })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToListAsync();

            return Ok(data);
        }
        [HttpGet("revenue-pdf")]
        public async Task<IActionResult> ExportRevenuePdf([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            try
            {
                var payments = await _context.Payments
                    .Include(p => p.RentalContract)
                    .Where(p => p.PaymentDate.Date >= from.Date && p.PaymentDate.Date <= to.Date)
                    .OrderBy(p => p.PaymentDate)
                    .ToListAsync();
                var pdfService = new PdfService();
                var pdfBytes = pdfService.GenerateRevenueReportPdf(payments, from, to);
                string fileName = $"BaoCaoDoanhThu_{from:yyyyMMdd}_{to:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Lỗi tạo báo cáo", error = ex.Message });
            }
        }
    }
}