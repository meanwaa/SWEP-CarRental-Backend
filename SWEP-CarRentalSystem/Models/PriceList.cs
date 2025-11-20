namespace SWEP_CarRentalSystem.Models
{
    public class PriceList
    {
        public int PriceListId { get; set; }
        public int VehicleTypeId { get; set; }
        public decimal PricePerDay { get; set; }
        public string Currency { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsDeleted { get; set; }

        // Navigation
        public VehicleType VehicleType { get; set; }
    }

}
