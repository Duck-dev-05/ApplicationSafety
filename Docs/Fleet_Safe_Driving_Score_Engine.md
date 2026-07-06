# Fleet Safe Driving Score Engine

Develop a Fleet Safe Driving Score [0–100] per trip/driver/vehicle system for Fleet Manager and OEM Analytics. The score aggregates driver behavior (attention, drowsiness from driver-facing video) and vehicle events (harsh braking, lane departure, speeding from telemetry simulator). The core output is a fleet-level dashboard: driver ranking, team-wide behavior analysis, and post-trip reports.

## Inputs
*   **Driver-facing video**: attention + drowsiness signals (optional input).
*   **Road-facing video**: lane marking, lead vehicle.
*   **Telemetry simulator**: steering, brake, throttle, speed, lane_offset.

## Output Requests
*   **Fleet Dashboard**: Driver ranking by Safe Driving Score — sortable, filterable by day/week/month.
*   **Per-trip Score Report**: Total score + breakdown for each behavior, exportable (PDF/JSON).
*   **Score Timeline Chart**: Good/bad segments of the trip, map to GPS trace if available.
*   **Top 3 most dangerous behaviors of the fleet during the period**, with timestamp evidence.
*   **REST API endpoint**: Returns score + breakdown by vehicle_id / trip_id.
