using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ProviderService> ProviderServices => Set<ProviderService>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(100);
        });

        builder.Entity<ProviderService>(entity =>
        {
            entity.ToTable("ProviderServices", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProviderServices_Price_NonNegative",
                    "`Price` >= 0");
                table.HasCheckConstraint(
                    "CK_ProviderServices_Duration_Positive",
                    "`EstimatedDurationMinutes` > 0");
            });

            entity.HasKey(service => service.Id);
            entity.Property(service => service.ServiceName)
                .HasMaxLength(120)
                .IsRequired();
            entity.Property(service => service.Category)
                .HasMaxLength(40)
                .IsRequired()
                .HasDefaultValue(ServiceCategories.General);
            entity.Property(service => service.Description)
                .HasMaxLength(2000);
            entity.Property(service => service.Price)
                .HasPrecision(10, 2);
            entity.Property(service => service.IsActive)
                .HasDefaultValue(true);
            entity.Property(service => service.CreatedAtUtc)
                .HasColumnType("datetime(6)");
            entity.Property(service => service.UpdatedAtUtc)
                .HasColumnType("datetime(6)");
            entity.HasIndex(service => new { service.ProviderUserId, service.IsActive });
            entity.HasIndex(service => new { service.Category, service.IsActive });
            entity.HasOne(service => service.Provider)
                .WithMany()
                .HasForeignKey(service => service.ProviderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Booking>(entity =>
        {
            entity.ToTable("Bookings", table =>
            {
                table.HasCheckConstraint(
                    "CK_Bookings_Price_NonNegative",
                    "`PriceSnapshot` >= 0");
                table.HasCheckConstraint(
                    "CK_Bookings_Status_Known",
                    "`Status` IN ('Pending','Assigned','Accepted','InProgress','Completed','Rejected','Cancelled')");
            });

            entity.HasKey(booking => booking.Id);
            entity.Property(booking => booking.BookingDate)
                .HasColumnType("date");
            entity.Property(booking => booking.PreferredTime)
                .HasColumnType("time(0)");
            entity.Property(booking => booking.CustomerAddress)
                .HasMaxLength(300)
                .IsRequired();
            entity.Property(booking => booking.City)
                .HasMaxLength(80)
                .IsRequired();
            entity.Property(booking => booking.CustomerNotes)
                .HasMaxLength(1000);
            entity.Property(booking => booking.PriceSnapshot)
                .HasPrecision(10, 2);
            entity.Property(booking => booking.Status)
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(booking => booking.CreatedAtUtc)
                .HasColumnType("datetime(6)");
            entity.Property(booking => booking.UpdatedAtUtc)
                .HasColumnType("datetime(6)");
            entity.HasIndex(booking => new { booking.CustomerUserId, booking.ServiceId, booking.BookingDate });
            entity.HasIndex(booking => new { booking.ProviderUserId, booking.Status });
            entity.HasIndex(booking => booking.Status);
            entity.HasOne(booking => booking.Customer)
                .WithMany()
                .HasForeignKey(booking => booking.CustomerUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(booking => booking.Provider)
                .WithMany()
                .HasForeignKey(booking => booking.ProviderUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(booking => booking.Service)
                .WithMany()
                .HasForeignKey(booking => booking.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
