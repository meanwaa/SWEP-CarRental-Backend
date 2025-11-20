using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class ContractDetailDto
    {
        public int VehicleTypeId { get; set; }
        public List<int>? VehicleIds { get; set; }
        public int Quantity { get; set; }
        public List<int>? SpecificVehicleIds { get; set; }
    }
}
