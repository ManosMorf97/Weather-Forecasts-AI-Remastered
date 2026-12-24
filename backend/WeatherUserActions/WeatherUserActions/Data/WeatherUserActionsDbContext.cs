using Microsoft.EntityFrameworkCore;
using WeatherUserActions.Models;

namespace WeatherUserActions.Data
{
    public class WeatherUserActionsDbContext : DbContext
    {
        public WeatherUserActionsDbContext(DbContextOptions<WeatherUserActionsDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<City> Cities => Set<City>();
        public DbSet<ForecastingService> ForecastingServices => Set<ForecastingService>();
        public DbSet<CitySite> CitySites => Set<CitySite>();
        public DbSet<UserCitySite> UserCitySites => Set<UserCitySite>();
        public DbSet<UserService> UserServices => Set<UserService>();
        public DbSet<Forecast> Forecasts => Set<Forecast>();
        public DbSet<Rating> Ratings => Set<Rating>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<AnalyticsReportBatch> AnalyticsReportBatches => Set<AnalyticsReportBatch>();
        public DbSet<AnalyticsReport> AnalyticsReports => Set<AnalyticsReport>();
        public DbSet<AnalyticsReportCityMetric> AnalyticsReportCityMetrics => Set<AnalyticsReportCityMetric>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserCitySite>()
                .HasKey(ucs => new { ucs.UserId, ucs.CitySiteId });

            modelBuilder.Entity<UserService>()
                .HasKey(us => new { us.UserId, us.ServiceId });

            modelBuilder.Entity<CitySite>()
                .HasIndex(cs => new { cs.CityId, cs.ServiceId })
                .IsUnique();

            modelBuilder.Entity<Forecast>()
                .HasIndex(f => new { f.CitySiteId, f.Timestamp, f.Type })
                .IsUnique();

            modelBuilder.Entity<Rating>(entity =>
            {
                entity.HasIndex(r => new { r.UserId, r.ForecastId })
                    .IsUnique();

                // Deleting old forecasts must not lose their ratings - the rating stays, unlinked.
                entity.HasOne(rating => rating.Forecast)
                    .WithMany(forecast => forecast.Ratings)
                    .HasForeignKey(rating => rating.ForecastId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Restrict, not Cascade: CitySite already reaches Rating via Forecast (Cascade then
                // SET NULL), and SQL Server rejects two cascade paths into one table. Deleting a
                // CitySite therefore means deleting its ratings first, in the same transaction.
                entity.HasOne(rating => rating.CitySite)
                    .WithMany(citySite => citySite.Ratings)
                    .HasForeignKey(rating => rating.CitySiteId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Forecast>(entity =>
            {
                entity.Property(f => f.Temperature).HasPrecision(3, 1);
                entity.Property(f => f.Humidity).HasPrecision(5, 2);
                entity.Property(f => f.WindSpeed).HasPrecision(5, 2);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Forecasts_Temperature", "[Temperature] >= -90 AND [Temperature] <= 60");
                    t.HasCheckConstraint("CK_Forecasts_Humidity", "[Humidity] >= 0 AND [Humidity] <= 100");
                    t.HasCheckConstraint("CK_Forecasts_WindSpeed", "[WindSpeed] >= 0 AND [WindSpeed] <= 253");
                });
            });

            modelBuilder.Entity<City>(entity =>
            {
                entity.Property(c => c.Latitude).HasPrecision(11, 8);
                entity.Property(c => c.Longitude).HasPrecision(11, 8);

                entity.HasIndex(c => new { c.Name, c.Country, c.Latitude, c.Longitude })
                    .IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Cities_Latitude", "[Latitude] >= -90 AND [Latitude] <= 90");
                    t.HasCheckConstraint("CK_Cities_Longitude", "[Longitude] >= -180 AND [Longitude] <= 180");
                });
            });

            modelBuilder.Entity<AnalyticsReportBatch>(entity =>
            {
                // The delivery pass scans for batches that still need emailing.
                entity.HasIndex(batch => batch.DeliveredAt).HasFilter("[DeliveredAt] IS NULL");

                entity.HasMany(batch => batch.Reports)
                    .WithOne(report => report.Batch)
                    .HasForeignKey(report => report.BatchId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AnalyticsReport>(entity =>
            {
                // The generation pass scans by Status. Lookups by BatchId (the worker's delivery
                // pass, and UC9) are served by the batch foreign-key index.
                entity.HasIndex(report => report.Status);
            });

            modelBuilder.Entity<AnalyticsReportCityMetric>(entity =>
            {
                entity.HasOne(metric => metric.Report)
                    .WithMany(report => report.CityMetrics)
                    .HasForeignKey(metric => metric.ReportId)
                    .OnDelete(DeleteBehavior.Cascade);

                // City is reference data - deleting one must not cascade into report history, and
                // keeping it Cascade here would give SQL Server two delete paths into this table.
                entity.HasOne(metric => metric.City)
                    .WithMany()
                    .HasForeignKey(metric => metric.CityId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(metric => new { metric.ReportId, metric.CityId }).IsUnique();

                foreach (var decimalProperty in new[]
                {
                    nameof(AnalyticsReportCityMetric.AvgTemperature), nameof(AnalyticsReportCityMetric.StdDevTemperature),
                    nameof(AnalyticsReportCityMetric.MinTemperature), nameof(AnalyticsReportCityMetric.MaxTemperature),
                    nameof(AnalyticsReportCityMetric.AvgHumidity), nameof(AnalyticsReportCityMetric.StdDevHumidity),
                    nameof(AnalyticsReportCityMetric.MinHumidity), nameof(AnalyticsReportCityMetric.MaxHumidity),
                    nameof(AnalyticsReportCityMetric.AvgWindSpeed), nameof(AnalyticsReportCityMetric.StdDevWindSpeed),
                    nameof(AnalyticsReportCityMetric.MinWindSpeed), nameof(AnalyticsReportCityMetric.MaxWindSpeed),
                })
                {
                    entity.Property(decimalProperty).HasPrecision(6, 2);
                }
            });
        }
    }
}
