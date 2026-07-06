using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ApplicationSafety.Services
{
    public class RiskFusionEngine
    {
        // Weights for the fusion score
        private const double DmsWeight = 0.40;
        private const double TtcWeight = 0.40;
        private const double TelemetryWeight = 0.20;

        public FusionScoreResult CalculateUnifiedRiskScore(
            double dmsPenaltyFactor, // 0.0 (good) to 1.0 (bad)
            double shortestTtc,      // seconds, e.g., 99.9 down to 0.1
            double speedOverLimit,   // km/h over limit
            double harshBrakeCount)
        {
            // 1. DMS Risk (0 to 100)
            double dmsRisk = Math.Min(100, dmsPenaltyFactor * 100);

            // 2. TTC Risk (0 to 100) - Exponential increase as TTC drops below 5s
            double ttcRisk = 0;
            if (shortestTtc < 5.0)
            {
                ttcRisk = Math.Min(100, (5.0 - shortestTtc) * 20); // 0s = 100 risk, 5s = 0 risk
            }

            // 3. Telemetry Risk (0 to 100)
            double speedRisk = Math.Min(50, speedOverLimit * 2); 
            double brakeRisk = Math.Min(50, harshBrakeCount * 10);
            double telemetryRisk = Math.Min(100, speedRisk + brakeRisk);

            // Fusion
            double totalRisk = (dmsRisk * DmsWeight) + (ttcRisk * TtcWeight) + (telemetryRisk * TelemetryWeight);
            
            // Safe Driving Score is inverse of risk
            int finalScore = (int)Math.Max(0, 100 - totalRisk);

            // SHAP-style explainability breakdown (percentage of risk)
            double sumRisk = (dmsRisk * DmsWeight) + (ttcRisk * TtcWeight) + (telemetryRisk * TelemetryWeight);
            
            var shap = new Dictionary<string, double>();
            if (sumRisk > 0)
            {
                shap["Driver_State"] = Math.Round(((dmsRisk * DmsWeight) / sumRisk) * 100, 1);
                shap["Road_Risk"] = Math.Round(((ttcRisk * TtcWeight) / sumRisk) * 100, 1);
                shap["Vehicle_Handling"] = Math.Round(((telemetryRisk * TelemetryWeight) / sumRisk) * 100, 1);
            }
            else
            {
                shap["Driver_State"] = 0;
                shap["Road_Risk"] = 0;
                shap["Vehicle_Handling"] = 0;
            }

            return new FusionScoreResult
            {
                UnifiedScore = finalScore,
                TotalRiskLevel = totalRisk,
                ShapBreakdown = shap
            };
        }
    }

    public class FusionScoreResult
    {
        [JsonPropertyName("unified_score")]
        public int UnifiedScore { get; set; }

        [JsonPropertyName("total_risk_level")]
        public double TotalRiskLevel { get; set; }

        [JsonPropertyName("shap_breakdown")]
        public Dictionary<string, double> ShapBreakdown { get; set; }
    }
}
