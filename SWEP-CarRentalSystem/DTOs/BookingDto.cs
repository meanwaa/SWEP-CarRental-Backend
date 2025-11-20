using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class BookingDto
    {
        public int CustomerId { get; set; }
        public int VehicleTypeId { get; set; }
        public int Quantity { get; set; }
        public DateTime DesiredFrom { get; set; }
        public DateTime DesiredTo { get; set; }
        public string ContactPhone { get; set; }
        public string Notes { get; set; }

        public string? Brand { get; set; }
        public string? Model { get; set; }

    }
}
