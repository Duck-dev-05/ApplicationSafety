# Vision-based Collision Risk Monitor

The Collision Risk Monitor system is built using cameras (vision-only, no radar): it continuously estimates Time-To-Collision (TTC) from road-facing video and a telemetry simulator, detecting and recording high-risk collision events. The pipeline processes vehicle data and continuously streams results to the cloud — the core output being a remote risk dashboard for Fleet Managers to monitor remotely and make intervention decisions.

## Inputs
*   **Road-facing video**: vehicle, pedestrian, obstacle detection.
*   **Telemetry simulator**: ego speed, brake state, steering angle.
*   **Driver-facing video**: brake reaction detection — auxiliary input.

## Output Requests
*   **TTC Stream Log**: Time-series TTC per frame file with timestamp, confidence level, and object type — can be exported as CSV/JSON.
*   **Collision Risk Event List**: List of TTC events exceeding the danger threshold, with clip evidence and severity label.
*   **Fleet Risk Dashboard**: Number of near-misses per vehicle/driver, heatmap of dangerous routes.
*   **Per-trip Risk Summary Report**: Number of events, shortest TTC, distribution of object types causing risk.
*   **Annotated video export**: TTC overlay + risk level label for each dangerous event.
