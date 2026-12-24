namespace WeatherUserActions.Tests.Fakes
{
    // A clock stuck at one instant, so rules based on "today" give the same result whenever
    // the tests run.
    public class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        private FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        // Noon UTC on the given day - far from midnight, so no time-zone edge cases.
        public static FixedTimeProvider On(DateOnly day) =>
            new(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
