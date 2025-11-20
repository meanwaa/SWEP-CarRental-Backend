using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Models;

namespace SWEP_CarRentalSystem.Data
{
    public class CarRentalDbContext : DbContext
    {
        public CarRentalDbContext(DbContextOptions<CarRentalDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<VehicleType> VehicleTypes { get; set; }
        public DbSet<PriceList> PriceLists { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<RentalContract> RentalContracts { get; set; }
        public DbSet<RentalContractDetail> RentalContractDetails { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USER - ROLE
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany()
                .HasForeignKey(u => u.RoleId);

            // CUSTOMER - USER
            modelBuilder.Entity<Customer>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // VEHICLE - VEHICLETYPE
            modelBuilder.Entity<Vehicle>()
                .HasOne(v => v.VehicleType)
                .WithMany()
                .HasForeignKey(v => v.VehicleTypeId);

            // PRICELIST - VEHICLETYPE
            modelBuilder.Entity<PriceList>()
                .HasOne(p => p.VehicleType)
                .WithMany()
                .HasForeignKey(p => p.VehicleTypeId);

            // BOOKING - CUSTOMER
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Customer)
                .WithMany()
                .HasForeignKey(b => b.CustomerId);

            // BOOKING - VEHICLETYPE
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.VehicleType)
                .WithMany()
                .HasForeignKey(b => b.VehicleTypeId);

            // RENTALCONTRACT - CUSTOMER
            modelBuilder.Entity<RentalContract>()
                .HasOne(rc => rc.Customer)
                .WithMany()
                .HasForeignKey(rc => rc.CustomerId);

            // RENTALCONTRACTDETAIL - RENTALCONTRACT
            modelBuilder.Entity<RentalContractDetail>()
                .HasOne(rcd => rcd.RentalContract)
                .WithMany(rc => rc.ContractDetails)
                .HasForeignKey(rcd => rcd.ContractId);

            // RENTALCONTRACTDETAIL - VEHICLE
            modelBuilder.Entity<RentalContractDetail>()
                .HasOne(rcd => rcd.Vehicle)
                .WithMany()
                .HasForeignKey(rcd => rcd.VehicleId);

            // RENTALCONTRACTDETAIL - VEHICLETYPE
            modelBuilder.Entity<RentalContractDetail>()
                .HasOne(rcd => rcd.VehicleType)
                .WithMany()
                .HasForeignKey(rcd => rcd.VehicleTypeId);

            // PAYMENT - RENTALCONTRACT
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.RentalContract)
                .WithMany()
                .HasForeignKey(p => p.ContractId);

            // NOTIFICATION - BOOKING
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.TargetBooking)
                .WithMany()
                .HasForeignKey(n => n.TargetBookingId);

            // NOTIFICATION - CUSTOMER
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.TargetCustomer)
                .WithMany()
                .HasForeignKey(n => n.TargetCustomerId);

            // SEED DATA
            modelBuilder.Entity<Role>().HasData(
                new Role
                {
                    RoleId = 1,
                    RoleName = "Admin",
                    Description = "Quản trị hệ thống",
                    CreatedAt = DateTime.Now,
                    IsDeleted = false
                },
                new Role
                {
                    RoleId = 2,
                    RoleName = "User",
                    Description = "Khách hàng thuê xe",
                    CreatedAt = DateTime.Now,
                    IsDeleted = false
                }
            );
        }
    }
}
