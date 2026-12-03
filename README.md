# IoT Monitor

A small industrial IoT monitoring system: simulated devices publish telemetry over MQTT, a .NET service validates and stores it in PostgreSQL, and a live dashboard shows device status, charts and alerts.

![Dashboard](docs/dashboard.png)

## Architecture

```
Simulated devices (hosted in Api) --MQTT--> Mosquitto --> IngestService --> PostgreSQL
                                                                               |
                                                  Dashboard <-- REST API (Api) <-+
```

- **IngestService**: .NET worker. Subscribes to `factory/+/telemetry`, validates each message, stores readings, and records alerts when temperature or vibration exceed limits.
- **Api**: ASP.NET Core minimal API. Serves readings, devices and alerts, hosts the device simulator, and serves the dashboard.
- **IotMonitor.Data**: shared EF Core models and DbContext (PostgreSQL via Npgsql).
- **Dashboard**: plain HTML, CSS and JavaScript with Chart.js. Start or stop simulated devices and trigger faults from the browser.

## Tech stack

C#, .NET, ASP.NET Core, Entity Framework Core, PostgreSQL, MQTT (Mosquitto, MQTTnet), Docker Compose, Chart.js

## Running locally

Requirements: .NET SDK, Docker Desktop, Git.

```bash
git clone https://github.com/hassanelbadawy/iot-monitor.git
cd iot-monitor

docker compose up -d                                   # Mosquitto + PostgreSQL
dotnet ef database update --project src/IotMonitor.Data --startup-project src/IngestService

dotnet run --project src/IngestService                 # terminal 1
dotnet run --project src/Api                           # terminal 2
```

Open http://localhost:5056, press **Start all**, and watch the data flow.

> The database password in `appsettings.json` and `docker-compose.yml` is a local development default. Change it for any real deployment.

## API

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/devices` | Latest reading per device |
| GET | `/api/devices/{id}/readings?from=&to=&limit=` | Readings for one device |
| GET | `/api/alerts?limit=` | Most recent alerts |
| POST | `/api/simulator/devices/{id}/start` and `/stop` | Control a simulated device |
| POST | `/api/simulator/devices/{id}/fault` | Trigger a fault |

## Roadmap

- Unit tests and GitHub Actions CI
- Dockerfiles so the whole stack starts with `docker compose up`
- Per-device alert thresholds