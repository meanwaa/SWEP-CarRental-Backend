using Microsoft.AspNetCore.Mvc;
using SWEP_CarRentalSystem.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SWEP_CarRentalSystem.DTOs
{
    public class ContractDto
    {
        public int ContractId { get; set; }
        public int CustomerId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string PickupLocation { get; set; }
        public string ReturnLocation { get; set; }
        public string PaymentMethod { get; set; }
        public string Notes { get; set; }
        [Required]
        public List<ContractDetailDto> ContractDetails { get; set; }
        public List<int>? SourceBookingIds { get; set; }
    }
}
