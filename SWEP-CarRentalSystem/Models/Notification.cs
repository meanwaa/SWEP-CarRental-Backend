namespace SWEP_CarRentalSystem.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }
        public int? TargetBookingId { get; set; }
        public int? TargetCustomerId { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool Sent { get; set; }
        public DateTime? SentAt { get; set; }
        public bool IsDeleted { get; set; }

        // Navigation
        public Booking TargetBooking { get; set; }
        public Customer TargetCustomer { get; set; }
    }
}
