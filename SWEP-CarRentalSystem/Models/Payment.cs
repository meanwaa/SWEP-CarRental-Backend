namespace SWEP_CarRentalSystem.Models
{
    public class Payment
    {
        public int PaymentId { get; set; }
        public int ContractId { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string PaymentType { get; set; } // Deposit, Final, Additional
        public string PaymentMethod { get; set; }
        public string Notes { get; set; }

        // Navigation
        public RentalContract RentalContract { get; set; }
    }
}
