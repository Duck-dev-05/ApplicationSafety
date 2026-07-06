using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ApplicationSafety.Models;

namespace ApplicationSafety.Services
{
    public class LLMCoachingService
    {
        private readonly HttpClient _httpClient;

        public LLMCoachingService()
        {
            _httpClient = new HttpClient();
            // Optional: increase timeout for slow local models
            _httpClient.Timeout = TimeSpan.FromSeconds(60);
        }

        public async Task<string[]> GenerateCoachingReportAsync(TripScoreReport report)
        {
            try
            {
                // Ollama default local endpoint
                string url = "http://localhost:11434/api/generate";
                
                string prompt = $@"
Act as a safe driving coach. The driver just finished a trip with a safety score of {report.SafeDrivingScore}/100.
Breakdown:
- Harsh Braking: {report.Breakdown.HarshBraking}
- Lane Departures: {report.Breakdown.LaneDeparture}
- Attention Drops (Drowsiness/Distraction): {report.Breakdown.AttentionDrops}
- Shortest Time-To-Collision: {report.ShortestTtc:F1}s

Provide a brief, supportive post-trip coaching report highlighting exactly 3 actionable areas for improvement based on this data.
Format your entire response as a valid JSON array of strings containing ONLY the 3 bullet points, for example:
[""Point 1..."", ""Point 2..."", ""Point 3...""]
Do NOT wrap in markdown blocks like ```json. Just output the array.";

                var requestBody = new
                {
                    model = "llama3.2:1b", // Changed to a much smaller model for lower storage and RAM usage
                    prompt = prompt,
                    stream = false,
                    format = "json" // Tell Ollama to try to output JSON
                };

                var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);
                response.EnsureSuccessStatusCode();

                var jsonResponse = await response.Content.ReadAsStringAsync();
                
                using var document = JsonDocument.Parse(jsonResponse);
                var root = document.RootElement;
                var text = root.GetProperty("response").GetString();

                if (!string.IsNullOrEmpty(text))
                {
                    var cleanText = text.Trim();
                    if (cleanText.StartsWith("```json")) cleanText = cleanText.Substring(7);
                    if (cleanText.EndsWith("```")) cleanText = cleanText.Substring(0, cleanText.Length - 3);
                    cleanText = cleanText.Trim();

                    var items = JsonSerializer.Deserialize<string[]>(cleanText);
                    if (items != null && items.Length >= 3)
                    {
                        return new[] { items[0], items[1], items[2] };
                    }
                    if (items != null)
                    {
                        return items;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ollama API Error: {ex.Message}");
            }

            return new[]
            {
                "Local AI Error: Make sure Ollama is running.",
                "Ensure you have pulled the model (e.g., 'ollama run llama3').",
                "Try again once the server is ready."
            };
        }

        public async Task DispatchCoachingReportAsync(TripScoreReport report, FusionScoreResult fusionResult, string driverEmail)
        {
            try
            {
                var coachingPoints = await GenerateCoachingReportAsync(report);
                
                var payload = new
                {
                    driver_email = driverEmail,
                    trip_id = report.TripId,
                    unified_risk_score = fusionResult.UnifiedScore,
                    shap_breakdown = fusionResult.ShapBreakdown,
                    coaching_insights = coachingPoints,
                    timestamp = DateTime.UtcNow.ToString("o")
                };

                // Mock dispatch to a webhook or email service
                System.Diagnostics.Debug.WriteLine($"[DISPATCH] Sending Automated Coaching Report to {driverEmail} for Trip {report.TripId}");
                string jsonPayload = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
                System.Diagnostics.Debug.WriteLine(jsonPayload);

                // In a real application, you'd HTTP POST to an email provider API like SendGrid or an internal webhook:
                // var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                // await _httpClient.PostAsync("https://api.your-email-provider.com/v1/send", content);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to dispatch coaching report: {ex.Message}");
            }
        }
    }
}
