namespace Simulator;

public record Reading(
    string DeviceId,
    double Temperature,
    double Vibration,
    DateTime Timestamp);