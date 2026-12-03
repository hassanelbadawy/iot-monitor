namespace IngestService;

public record TelemetryMessage(
    string DeviceId,
    double Temperature,
    double Vibration,
    DateTime Timestamp);