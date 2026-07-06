using System.Text.Json.Serialization;

namespace ApplicationSafety.Models
{
    public class TripScoreReport
    {
        [JsonPropertyName("trip_id")]
        public string TripId { get; set; } = "TRP-CURRENT";

        [JsonPropertyName("vehicle_id")]
        public string VehicleId { get; set; } = "V-001";

        [JsonPropertyName("driver_id")]
        public string DriverId { get; set; } = "DRV-001";

        [JsonPropertyName("safe_driving_score")]
        public int SafeDrivingScore { get; set; }

        [JsonPropertyName("breakdown")]
        public ScoreBreakdown Breakdown { get; set; } = new ScoreBreakdown();

        [JsonPropertyName("shortest_ttc")]
        public double ShortestTtc { get; set; } = 99.9;

        [JsonPropertyName("score_timeline")]
        public System.Collections.Generic.List<ScoreEvent> ScoreTimeline { get; set; } = new System.Collections.Generic.List<ScoreEvent>();
    }

    public class ScoreEvent
    {
        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("event_type")]
        public string EventType { get; set; }

        [JsonPropertyName("points_deducted")]
        public int PointsDeducted { get; set; }

        [JsonPropertyName("current_score")]
        public int CurrentScore { get; set; }
    }

    public class ScoreBreakdown
    {
        [JsonPropertyName("harsh_braking")]
        public int HarshBraking { get; set; }

        [JsonPropertyName("lane_departure")]
        public int LaneDeparture { get; set; }

        [JsonPropertyName("attention_drops")]
        public int AttentionDrops { get; set; }
    }
}
