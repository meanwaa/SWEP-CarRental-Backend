namespace SWEP_CarRentalSystem.Models
{
    public class Booking
    {
        public int BookingId { get; set; }
        public int CustomerId { get; set; }
        public int VehicleTypeId { get; set; }
        public int Quantity { get; set; }
        public DateTime DesiredFrom { get; set; }
        public DateTime DesiredTo { get; set; }
        public DateTime? ExpectedAvailableDate { get; set; }
        public string ContactPhone { get; set; }
        public string Notes { get; set; }

        public string? Brand { get; set; }
        public string? Model { get; set; }
        public string BookingStatus { get; set; } // Pending, Confirmed, Cancelled
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Customer Customer { get; set; }
        public VehicleType VehicleType { get; set; }
    }
}
