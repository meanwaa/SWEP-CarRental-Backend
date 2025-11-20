namespace SWEP_CarRentalSystem.Models
{
    public class Customer
    {
        public int CustomerId { get; set; }
        public string FullName { get; set; }
        public string IdNumber { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Organization { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public int? UserId { get; set; }
        public string? AvatarUrl { get; set; }

        // Navigation
        public User User { get; set; }
    }

}
