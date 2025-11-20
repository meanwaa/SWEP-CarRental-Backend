namespace SWEP_CarRentalSystem.Models
{
    public class VehicleType
    {
        public int VehicleTypeId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public int Capacity { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }
}
