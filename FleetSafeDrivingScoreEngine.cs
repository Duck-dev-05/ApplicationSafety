using System;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApplicationSafety.Models;
using ApplicationSafety.Services;

namespace ApplicationSafety
{
    public enum VehicleEventType
    {
        NearMiss,
        HarshBraking,
        LaneDeparture
    }

    public class FleetSafeDrivingScoreEngine : IDisposable
    {
        private readonly TripScoreReport _report;
        private readonly LLMCoachingService _coachingService;
        private HttpListener? _httpListener;
        private CancellationTokenSource? _cts;
        private DateTime _lastDriverPenalty = DateTime.MinValue;
        private DateTime _lastVehiclePenalty = DateTime.MinValue;

        public int CurrentScore => _report.SafeDrivingScore;

        public FleetSafeDrivingScoreEngine()
        {
            _report = new TripScoreReport
            {
                SafeDrivingScore = 100
            };
            _coachingService = new LLMCoachingService();
        }

        public void StartApiServer(int port = 8080)
        {
            _cts = new CancellationTokenSource();
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add($"http://localhost:{port}/api/score/trip/");
            _httpListener.Prefixes.Add($"http://localhost:{port}/api/coaching/trip/");
            
            try
            {
                _httpListener.Start();
                Task.Run(() => ListenAsync(_cts.Token));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to start Score Engine API: {ex.Message}");
            }
        }

        private async Task ListenAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _httpListener != null && _httpListener.IsListening)
            {
                try
                {
                    var context = await _httpListener.GetContextAsync();
                    
                    var response = context.Response;
                    var request = context.Request;
                    response.ContentType = "application/json";
                    response.StatusCode = (int)HttpStatusCode.OK;

                    // Enable CORS for local testing/dashboards
                    response.AddHeader("Access-Control-Allow-Origin", "*");

                    string jsonString;
                    if (request.Url?.AbsolutePath.Contains("/coaching/trip") == true)
                    {
                        var coachingPoints = await _coachingService.GenerateCoachingReportAsync(_report);
                        jsonString = JsonSerializer.Serialize(new { coaching_points = coachingPoints }, new JsonSerializerOptions { WriteIndented = true });
                    }
                    else
                    {
                        jsonString = JsonSerializer.Serialize(_report, new JsonSerializerOptions { WriteIndented = true });
                    }

                    byte[] buffer = System.Text.Encoding.UTF8.GetBytes(jsonString);
                    
                    response.ContentLength64 = buffer.Length;
                    using (var output = response.OutputStream)
                    {
                        await output.WriteAsync(buffer, 0, buffer.Length);
                    }
                }
                catch (HttpListenerException)
                {
                    // Listener stopped
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
                }
            }
        }

        public void RecordDriverBehavior(SafetyAlertType alertType)
        {
            if ((DateTime.Now - _lastDriverPenalty).TotalSeconds < 1.5)
                return;

            _lastDriverPenalty = DateTime.Now;
            int penalty = 0;
            switch (alertType)
            {
                case SafetyAlertType.Drowsiness:
                    penalty = 2;
                    _report.Breakdown.AttentionDrops++;
                    break;
                case SafetyAlertType.Distraction:
                case SafetyAlertType.GazeAway:
                case SafetyAlertType.Headphones:
                    penalty = 1;
                    _report.Breakdown.AttentionDrops++;
                    break;
            }

            ApplyPenalty(penalty, alertType.ToString());
        }

        public void RecordVehicleEvent(VehicleEventType eventType, double ttc = 99.9)
        {
            if (ttc < _report.ShortestTtc)
                _report.ShortestTtc = ttc;

            if ((DateTime.Now - _lastVehiclePenalty).TotalSeconds < 1.5)
                return;

            _lastVehiclePenalty = DateTime.Now;
            int penalty = 0;
            switch (eventType)
            {
                case VehicleEventType.NearMiss:
                    penalty = 1;
                    _report.Breakdown.HarshBraking++;
                    break;
                case VehicleEventType.HarshBraking:
                    penalty = 2;
                    _report.Breakdown.HarshBraking++;
                    break;
                case VehicleEventType.LaneDeparture:
                    penalty = 1;
                    _report.Breakdown.LaneDeparture++;
                    break;
            }

            ApplyPenalty(penalty, eventType.ToString());
        }

        private void ApplyPenalty(int points, string eventType)
        {
            _report.SafeDrivingScore = Math.Max(0, _report.SafeDrivingScore - points);
            
            _report.ScoreTimeline.Add(new ScoreEvent
            {
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                EventType = eventType,
                PointsDeducted = points,
                CurrentScore = _report.SafeDrivingScore
            });

            SaveTripData();
        }

        private void SaveTripData()
        {
            try
            {
                var dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
                if (!System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                var file = System.IO.Path.Combine(dir, $"{_report.TripId}.json");
                var json = JsonSerializer.Serialize(_report, new JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(file, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save trip data: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            if (_httpListener != null)
            {
                try {
                    if (_httpListener.IsListening)
                        _httpListener.Stop();
                    _httpListener.Close();
                } catch { }
            }
        }
    }
}
