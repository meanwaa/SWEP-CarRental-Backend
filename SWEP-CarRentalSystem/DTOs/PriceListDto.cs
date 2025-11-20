using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class PriceListDto
    {
        public int VehicleTypeId { get; set; }
        public decimal PricePerDay { get; set; }
        public string Currency { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
    }
}
