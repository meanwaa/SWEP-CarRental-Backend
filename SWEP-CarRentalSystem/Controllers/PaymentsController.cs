using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;

using SWEP_CarRentalSystem.Models;


namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;


        public PaymentsController(CarRentalDbContext context)
        {
            _context = context;

        }

        // GET: api/payments
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var payments = await _context.Payments
                .Include(p => p.RentalContract)
                    .ThenInclude(rc => rc.Customer)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.PaymentId,
                    p.ContractId,
                    ContractNumber = p.RentalContract.ContractNumber,
                    CustomerName = p.RentalContract.Customer.FullName,
                    p.PaymentDate,
                    p.Amount,
                    p.PaymentType,
                    p.PaymentMethod,
                    p.Notes
                })
                .ToListAsync();

            return Ok(payments);
        }

        // GET: api/payments/contract/5
        [HttpGet("contract/{contractId}")]
        public async Task<IActionResult> GetByContract(int contractId)
        {
            var payments = await _context.Payments
                .Where(p => p.ContractId == contractId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return Ok(payments);
        }

        // POST: api/payments
        [HttpPost]
        public async Task<IActionResult> CreateManualPayment([FromBody] Payment payment)
        {
            payment.PaymentDate = DateTime.Now;
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Ghi nhận thanh toán thành công" });
        }

    }
}
