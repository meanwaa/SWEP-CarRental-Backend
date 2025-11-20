using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;
using SWEP_CarRentalSystem.DTOs;
using SWEP_CarRentalSystem.Models;
using SWEP_CarRentalSystem.Helpers; 
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RentalContractsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public RentalContractsController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var contracts = await _context.RentalContracts
                    .Include(rc => rc.Customer)
                    .OrderByDescending(rc => rc.CreatedAt)
                    .Select(rc => new
                    {
                        rc.ContractId,
                        rc.ContractNumber,
                        rc.CustomerId,
                        CustomerName = rc.Customer.FullName,
                        CustomerPhone = rc.Customer.Phone,
                        rc.ContractDate,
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
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi tải danh sách hợp đồng", error = ex.Message });
            }
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetContract(int id)
        {
            try
            {
                var contract = await _context.RentalContracts
                    .Include(rc => rc.Customer)
                    .Include(rc => rc.ContractDetails)
                        .ThenInclude(cd => cd.Vehicle)
                            .ThenInclude(v => v.VehicleType)
                    .FirstOrDefaultAsync(rc => rc.ContractId == id);

                if (contract == null) return NotFound(new { message = "Không tìm thấy hợp đồng" });

                return Ok(contract);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi tải chi tiết hợp đồng", error = ex.Message });
            }
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateContract([FromBody] ContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (dto.StartDate >= dto.EndDate) return BadRequest(new { message = "Ngày kết thúc phải sau ngày bắt đầu" });

                var customer = await _context.Customers.FirstOrDefaultAsync(c => c.CustomerId == dto.CustomerId && !c.IsDeleted);
                if (customer == null) return NotFound(new { message = "Không tìm thấy khách hàng" });

                var todayStr = DateTime.Now.ToString("yyyyMMdd");
                var countToday = await _context.RentalContracts.CountAsync(c => c.ContractNumber.Contains(todayStr));
                var contractNumber = $"HD-{todayStr}-{(countToday + 1):D4}";

                var contract = new RentalContract
                {
                    ContractNumber = contractNumber,
                    CustomerId = dto.CustomerId,
                    ContractDate = DateTime.Now,
                    StartDate = dto.StartDate,
                    EndDate = dto.EndDate,
                    PickupLocation = dto.PickupLocation,
                    ReturnLocation = dto.ReturnLocation,
                    TotalAmount = 0,
                    DepositAmount = 0,
                    Currency = "VND",
                    ContractStatus = "Active",
                    Notes = dto.Notes,
                    CreatedAt = DateTime.Now
                };

                _context.RentalContracts.Add(contract);
                await _context.SaveChangesAsync(); 

                if (dto.SourceBookingIds != null && dto.SourceBookingIds.Any())
                {
                    var sourceBookings = await _context.Bookings
                        .Where(b => dto.SourceBookingIds.Contains(b.BookingId))
                        .ToListAsync();

                    foreach (var booking in sourceBookings)
                    {
                        booking.BookingStatus = "Completed";
                    }
                }
                decimal totalAmount = 0;
                int days = (int)(dto.EndDate - dto.StartDate).TotalDays;
                if (days <= 0) days = 1;

                foreach (var detailDto in dto.ContractDetails)
                {
                    var priceList = await _context.PriceLists
                        .Where(p => p.VehicleTypeId == detailDto.VehicleTypeId
                                 && !p.IsDeleted
                                 && p.EffectiveFrom <= DateTime.Now
                                 && (p.EffectiveTo == null || p.EffectiveTo >= DateTime.Now))
                        .OrderByDescending(p => p.EffectiveFrom)
                        .FirstOrDefaultAsync();

                    if (priceList == null) throw new Exception($"Không tìm thấy giá cho loại xe ID {detailDto.VehicleTypeId}");

                    List<Vehicle> selectedVehicles = new List<Vehicle>();

                    // Case A: Chọn xe cụ thể
                    if (detailDto.SpecificVehicleIds != null && detailDto.SpecificVehicleIds.Any())
                    {
                        var chosenVehicles = await _context.Vehicles
                            .Where(v => detailDto.SpecificVehicleIds.Contains(v.VehicleId) && !v.IsDeleted)
                            .ToListAsync();

                        foreach (var v in chosenVehicles)
                        {
                            var isBusy = await _context.RentalContractDetails
                                .Include(d => d.RentalContract)
                                .AnyAsync(d => d.VehicleId == v.VehicleId && d.RentalContract.ContractStatus == "Active"
                                            && d.RentalContract.StartDate < dto.EndDate && d.RentalContract.EndDate > dto.StartDate);

                            if (isBusy) throw new Exception($"Xe {v.LicensePlate} đang bận.");
                            if (v.Status == "Maintenance") throw new Exception($"Xe {v.LicensePlate} đang bảo trì.");
                        }
                        selectedVehicles = chosenVehicles;
                    }
                    // Case B: Tự động chọn xe
                    else
                    {
                        var busyIds = await _context.RentalContractDetails
                            .Include(d => d.RentalContract)
                            .Where(d => d.VehicleTypeId == detailDto.VehicleTypeId && d.RentalContract.ContractStatus == "Active"
                                     && d.RentalContract.StartDate < dto.EndDate && d.RentalContract.EndDate > dto.StartDate)
                            .Select(d => d.VehicleId).Distinct().ToListAsync();

                        selectedVehicles = await _context.Vehicles
                            .Where(v => v.VehicleTypeId == detailDto.VehicleTypeId && !v.IsDeleted
                                     && v.Status != "Maintenance" && !busyIds.Contains(v.VehicleId))
                            .Take(detailDto.Quantity)
                            .ToListAsync();

                        if (selectedVehicles.Count < detailDto.Quantity) throw new Exception($"Không đủ xe loại {detailDto.VehicleTypeId}.");
                    }

                    foreach (var vehicle in selectedVehicles)
                    {
                        var contractDetail = new RentalContractDetail
                        {
                            ContractId = contract.ContractId,
                            VehicleId = vehicle.VehicleId,
                            VehicleTypeId = detailDto.VehicleTypeId,
                            Quantity = 1,
                            PricePerDay = priceList.PricePerDay,
                            Days = days
                        };
                        _context.RentalContractDetails.Add(contractDetail);
                        vehicle.Status = "Rented";
                        totalAmount += (priceList.PricePerDay * days);
                    }
                }

                contract.TotalAmount = totalAmount;
                contract.DepositAmount = totalAmount * 0.5m;

                var depositPayment = new Payment
                {
                    ContractId = contract.ContractId,
                    PaymentDate = DateTime.Now,
                    Amount = contract.DepositAmount,
                    PaymentType = "Deposit",
                    PaymentMethod = dto.PaymentMethod,
                    Notes = "Thanh toán tiền cọc 50%"
                };
                _context.Payments.Add(depositPayment);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                try
                {
                    if (!string.IsNullOrEmpty(customer.Email))
                    {
                        var fullContract = await _context.RentalContracts
                            .Include(c => c.ContractDetails)
                                .ThenInclude(d => d.Vehicle)
                                    .ThenInclude(v => v.VehicleType)
                            .FirstOrDefaultAsync(c => c.ContractId == contract.ContractId);
                        var pdfService = new PdfService();
                        var pdfBytes = pdfService.GenerateContractPdf(fullContract, customer);
                        var emailService = new EmailService(); 

                        _ = Task.Run(() => emailService.SendContractEmailAsync(
                            customer.Email,
                            customer.FullName,
                            contract.ContractNumber,
                            pdfBytes 
                        ));
                    }
                }
                catch (Exception emailEx)
                {
                    Console.WriteLine("Lỗi gửi email: " + emailEx.Message);
                }
                return Ok(new
                {
                    message = "Tạo hợp đồng thành công",
                    contractId = contract.ContractId,
                    contractNumber = contract.ContractNumber,
                    totalAmount = contract.TotalAmount
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}/complete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CompleteContract(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var contract = await _context.RentalContracts
                    .Include(rc => rc.ContractDetails).ThenInclude(cd => cd.Vehicle)
                    .FirstOrDefaultAsync(rc => rc.ContractId == id);

                if (contract == null || contract.ContractStatus != "Active")
                    return BadRequest(new { message = "Hợp đồng không hợp lệ để hoàn thành" });

                var finalAmount = contract.TotalAmount - contract.DepositAmount;
                if (finalAmount > 0)
                {
                    _context.Payments.Add(new Payment
                    {
                        ContractId = contract.ContractId,
                        PaymentDate = DateTime.Now,
                        Amount = finalAmount,
                        PaymentType = "Final",
                        PaymentMethod = "Chuyển khoản",
                        Notes = $"Thanh toán 50% còn lại cho HĐ {contract.ContractNumber}"
                    });
                }

                foreach (var detail in contract.ContractDetails)
                {
                    if (detail.Vehicle != null) detail.Vehicle.Status = "Available";
                }

                contract.ContractStatus = "Completed";
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Hoàn thành hợp đồng thành công" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Lỗi server", error = ex.Message });
            }
        }

        [HttpPut("{id}/cancel")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CancelContract(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var contract = await _context.RentalContracts
                    .Include(rc => rc.ContractDetails).ThenInclude(cd => cd.Vehicle)
                    .FirstOrDefaultAsync(rc => rc.ContractId == id);

                if (contract == null || contract.ContractStatus == "Completed" || contract.ContractStatus == "Cancelled")
                    return BadRequest(new { message = "Không thể hủy hợp đồng này" });

                foreach (var detail in contract.ContractDetails)
                {
                    if (detail.Vehicle != null) detail.Vehicle.Status = "Available";
                }

                contract.ContractStatus = "Cancelled";
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Hủy hợp đồng thành công" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Lỗi server", error = ex.Message });
            }
        }

        [HttpGet("customer/{customerId}")]
        [Authorize]
        public async Task<IActionResult> GetByCustomer(int customerId)
        {
            var contracts = await _context.RentalContracts.Where(rc => rc.CustomerId == customerId).OrderByDescending(rc => rc.CreatedAt).ToListAsync();
            return Ok(contracts);
        }

        [HttpGet("{id}/payments")]
        public async Task<IActionResult> GetContractPayments(int id)
        {
            var payments = await _context.Payments.Where(p => p.ContractId == id).OrderByDescending(p => p.PaymentDate).ToListAsync();
            return Ok(payments);
        }

        [HttpGet("statistics")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetStatistics()
        {
            var totalContracts = await _context.RentalContracts.CountAsync();
            var activeContracts = await _context.RentalContracts.CountAsync(rc => rc.ContractStatus == "Active");
            var totalRevenue = await _context.Payments.SumAsync(p => (decimal?)p.Amount) ?? 0;
            return Ok(new { totalContracts, activeContracts, totalRevenue });
        }

        [HttpGet("my-contracts")]
        [Authorize]
        public async Task<IActionResult> GetMyContracts()
        {
            try
            {
                var currentUserId = JwtTokenHelper.GetUserIdFromToken(User);
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.UserId == currentUserId);

                if (customer == null)
                {
                    return BadRequest(new { message = "Không tìm thấy thông tin khách hàng liên kết với tài khoản này." });
                }
                var contracts = await _context.RentalContracts
                    .Include(rc => rc.Customer)
                    .Where(rc => rc.CustomerId == customer.CustomerId)
                    .OrderByDescending(rc => rc.CreatedAt)
                    .Select(rc => new
                    {
                        rc.ContractId,
                        rc.ContractNumber,
                        rc.ContractStatus,
                        rc.TotalAmount,
                        rc.StartDate,
                        rc.EndDate,
                        rc.CreatedAt
                    })
                    .ToListAsync();

                return Ok(contracts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi server", error = ex.Message });
            }
        }
    }
}