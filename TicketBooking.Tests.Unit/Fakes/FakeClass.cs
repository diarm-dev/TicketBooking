namespace TicketBooking.Test.Unit.Fakes;

public class FakeClock : TimeProvider
{ 
    private DateTimeOffset _now;

        public FakeClock(DateTime utcNow)
    {
        _now = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}