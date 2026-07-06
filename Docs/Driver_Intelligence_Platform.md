# Driver Intelligence Platform

Building a Driver Intelligence Platform — a comprehensive fleet monitoring platform that integrates all DMS signals into a single system serving OEMs and Fleet Managers. Three integrated tiers:
1.  **Live Fleet Monitor** — real-time status of each vehicle via telemetry simulator.
2.  **Behavior Analytics** — aggregates driver behavior from video and telemetry into actionable insights.
3.  **Risk Intelligence** — comprehensive, explainable fusion score for coaching and route planning decisions.

The entire system runs on an unified dashboard.

## Inputs
*   **Driver-facing video stream** (live replay or offline).
*   **Road-facing video + full telemetry** (from simulator).
*   **DMS state** from custom model or output of DMS-01 / DMS-04 / DMS-08 if modular.

## Output Requests
*   **Live Fleet Map Dashboard**: Real-time location and risk status of each vehicle, color-coded by risk level.
*   **Driver Behavior Analytics Panel**: Trend attention, drowsiness, and distraction by driver/route/time.
*   **Unified Risk Score per trip**: Integrates driver state, road risk, and vehicle events, with SHAP breakdown.
*   **Fleet-level Alert Log**: List of hazardous events for the entire fleet, filterable and exportable — for review and coaching.
*   **Automated Post-trip Coaching Report**: Highlights 3 areas for improvement per driver, sendable via email/API.
*   **Integration architecture diagram**: DMS signals → processing pipeline → dashboard data flow.
