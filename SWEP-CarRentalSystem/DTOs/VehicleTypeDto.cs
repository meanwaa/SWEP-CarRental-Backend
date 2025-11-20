using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class VehicleTypeDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int Capacity { get; set; }
        public string Description { get; set; }
    }
}
