using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WeatherUserActions.Models
{
    // unique (UserId, ForecastId)
    // ForecastId is nullable so a rating outlives its forecast (Forecast -> Rating is SET NULL).
    // CitySiteId keeps the rating tied to its city + service afterwards, so it still counts
    // toward that service's average rating.
    public class Rating
    {
        [Key]
        public int RatingId { get; set; }

        [ForeignKey(nameof(User))]
        [MaxLength(128)]
        public required string UserId { get; set; }
        public User User { get; set; } = null!;

        [ForeignKey(nameof(Forecast))]
        public int? ForecastId { get; set; }
        public Forecast? Forecast { get; set; }

        [ForeignKey(nameof(CitySite))]
        public int CitySiteId { get; set; }
        public CitySite CitySite { get; set; } = null!;

        public int Value { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
