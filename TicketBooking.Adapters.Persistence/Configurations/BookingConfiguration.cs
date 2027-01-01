using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(b => b.Id).ValueGeneratedNever();

        // V1 stored the status as text ("Pending", "Paid", "Cancelled").
        builder.Property(b => b.Status).HasConversion<string>();

        builder.HasMany(b => b.Items).WithOne().HasForeignKey(i => i.BookingId);
        builder.HasMany(b => b.Tickets).WithOne().HasForeignKey(t => t.BookingId);
    }
}
