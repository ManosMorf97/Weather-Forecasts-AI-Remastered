using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WeatherUserActions.Models;
using WeatherUserActions.Tests.Fixtures;
using Xunit;

namespace WeatherUserActions.Tests
{
    // The delete rules around Rating, checked against the real SQL Server foreign keys:
    // Forecast -> Rating is SET NULL (ratings survive forecast cleanup), CitySite -> Rating is
    // RESTRICT (deleting a CitySite needs its ratings removed first).
    [Collection(TestCollections.SqlServer)]
    public class RatingDeleteBehaviorTests : IAsyncLifetime
    {
        private readonly SqlServerFixture _fixture;

        public RatingDeleteBehaviorTests(SqlServerFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetDatabaseAsync();

        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task DeleteForecast_WithRating_KeepsRatingWithNullForecastId()
        {
            var uid = await SeedUserAsync();
            var citySiteId = await SeedCitySiteAsync();
            var forecastId = await SeedForecastAsync(citySiteId);
            await SeedRatingAsync(uid, forecastId, citySiteId, value: 4);

            await using (var db = _fixture.CreateDbContext())
            {
                await db.Forecasts.Where(forecast => forecast.ForecastId == forecastId).ExecuteDeleteAsync();
            }

            await using var verifyDb = _fixture.CreateDbContext();
            Assert.Equal(0, await verifyDb.Forecasts.CountAsync());
            var rating = await verifyDb.Ratings.SingleAsync();
            Assert.Null(rating.ForecastId);
            Assert.Equal(uid, rating.UserId);
            Assert.Equal(citySiteId, rating.CitySiteId);
            Assert.Equal(4, rating.Value);
        }

        [Fact]
        public async Task DeleteCitySite_WithRatings_IsBlockedAndChangesNothing()
        {
            var uid = await SeedUserAsync();
            var citySiteId = await SeedCitySiteAsync();
            var forecastId = await SeedForecastAsync(citySiteId);
            await SeedRatingAsync(uid, forecastId, citySiteId, value: 4);

            await using (var db = _fixture.CreateDbContext())
            {
                await Assert.ThrowsAsync<SqlException>(() =>
                    db.CitySites.Where(citySite => citySite.CitySiteId == citySiteId).ExecuteDeleteAsync());
            }

            await using var verifyDb = _fixture.CreateDbContext();
            Assert.Equal(citySiteId, (await verifyDb.CitySites.SingleAsync()).CitySiteId);
            Assert.Equal(forecastId, (await verifyDb.Forecasts.SingleAsync()).ForecastId);
            var rating = await verifyDb.Ratings.SingleAsync();
            Assert.Equal(uid, rating.UserId);
            Assert.Equal(forecastId, rating.ForecastId);
            Assert.Equal(citySiteId, rating.CitySiteId);
            Assert.Equal(4, rating.Value);
        }

        [Fact]
        public async Task DeleteCitySite_AfterDeletingItsRatingsInSameTransaction_RemovesCitySiteForecastsAndRatings()
        {
            var uid = await SeedUserAsync();
            var citySiteId = await SeedCitySiteAsync();
            var forecastId = await SeedForecastAsync(citySiteId);
            await SeedRatingAsync(uid, forecastId, citySiteId, value: 4);

            await using (var db = _fixture.CreateDbContext())
            {
                await using var transaction = await db.Database.BeginTransactionAsync();
                await db.Ratings.Where(rating => rating.CitySiteId == citySiteId).ExecuteDeleteAsync();
                await db.CitySites.Where(citySite => citySite.CitySiteId == citySiteId).ExecuteDeleteAsync();
                await transaction.CommitAsync();
            }

            await using var verifyDb = _fixture.CreateDbContext();
            Assert.Equal(0, await verifyDb.CitySites.CountAsync());
            Assert.Equal(0, await verifyDb.Forecasts.CountAsync());
            Assert.Equal(0, await verifyDb.Ratings.CountAsync());
            Assert.Equal(uid, (await verifyDb.Users.SingleAsync()).UserId);
        }

        private async Task<string> SeedUserAsync()
        {
            var uid = $"uid-{Guid.NewGuid():N}";
            await using var db = _fixture.CreateDbContext();
            db.Users.Add(new User { UserId = uid, CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
            return uid;
        }

        private async Task<int> SeedCitySiteAsync()
        {
            await using var db = _fixture.CreateDbContext();
            var citySite = new CitySite
            {
                City = new City { Name = "Athens", Country = "Greece", Latitude = 37.98m, Longitude = 23.72m },
                Service = new ForecastingService { Name = "OpenWeather", ApiEndpoint = "https://example.test" },
            };
            db.CitySites.Add(citySite);
            await db.SaveChangesAsync();
            return citySite.CitySiteId;
        }

        private async Task<int> SeedForecastAsync(int citySiteId)
        {
            await using var db = _fixture.CreateDbContext();
            var forecast = new Forecast
            {
                CitySiteId = citySiteId,
                Timestamp = DateTime.UtcNow.AddDays(-8),
                Type = "CURRENT",
                Temperature = 20m,
                Humidity = 50m,
                WindSpeed = 10m,
                DangerFlag = false,
                RetrievedAt = DateTime.UtcNow,
            };
            db.Forecasts.Add(forecast);
            await db.SaveChangesAsync();
            return forecast.ForecastId;
        }

        private async Task SeedRatingAsync(string uid, int forecastId, int citySiteId, int value)
        {
            await using var db = _fixture.CreateDbContext();
            db.Ratings.Add(new Rating
            {
                UserId = uid,
                ForecastId = forecastId,
                CitySiteId = citySiteId,
                Value = value,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
    }
}
