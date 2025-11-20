using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class VehicleDto
    {
        public string LicensePlate { get; set; }
        public int VehicleTypeId { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public int CurrentMileage { get; set; }
        public string Notes { get; set; }
    }

}
