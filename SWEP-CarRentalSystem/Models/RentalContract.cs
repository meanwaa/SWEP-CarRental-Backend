using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SWEP_CarRentalSystem.Models
{
    public class RentalContract
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ContractId { get; set; }
        public string ContractNumber { get; set; }
        public int CustomerId { get; set; }
        public DateTime ContractDate { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string PickupLocation { get; set; }
        public string ReturnLocation { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public string Currency { get; set; }
        public string ContractStatus { get; set; } // Active, Completed, Cancelled
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Customer Customer { get; set; }
        public List<RentalContractDetail> ContractDetails { get; set; }

    }
}
