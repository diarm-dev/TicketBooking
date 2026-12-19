using Microsoft.EntityFrameworkCore;
using TicketBooking.Bootstrap.Models;

namespace TicketBooking.Bootstrap.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingItem> BookingItems => Set<BookingItem>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Id-të i gjenerojmë vetë (Guid.NewGuid()), jo databaza
        b.Entity<Event>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<Seat>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<Customer>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<Booking>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<BookingItem>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<Ticket>().Property(x => x.Id).ValueGeneratedNever();

        // Dy klientë nuk mund të kenë të njëjtin email
        b.Entity<Customer>().HasIndex(x => x.Email).IsUnique();
    }
}