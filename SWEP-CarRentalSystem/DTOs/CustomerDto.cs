using Microsoft.AspNetCore.Mvc;

namespace SWEP_CarRentalSystem.DTOs
{
    public class CustomerDto
    {
        public string FullName { get; set; }
        public string IdNumber { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Organization { get; set; }
    }
}
