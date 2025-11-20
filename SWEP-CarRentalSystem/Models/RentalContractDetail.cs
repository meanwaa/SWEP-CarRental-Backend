using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SWEP_CarRentalSystem.Models
{
    public class RentalContractDetail
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ContractDetailId { get; set; }
        public int ContractId { get; set; }
        public int? VehicleId { get; set; }
        public int VehicleTypeId { get; set; }
        public int Quantity { get; set; }
        public decimal PricePerDay { get; set; }
        public int Days { get; set; }

        // Navigation
        public RentalContract RentalContract { get; set; }
        public Vehicle Vehicle { get; set; }
        public VehicleType VehicleType { get; set; }
    }
}
