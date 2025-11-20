namespace SWEP_CarRentalSystem.Models
{
    public class Vehicle
    {
        public int VehicleId { get; set; }
        public string LicensePlate { get; set; }
        public int VehicleTypeId { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public string Status { get; set; } // Available, Rented, Maintenance
        public int CurrentMileage { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public string? ImageUrl { get; set; }

        // Navigation
        public VehicleType VehicleType { get; set; }
    }

}
