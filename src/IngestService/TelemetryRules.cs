namespace IngestService;

public static class TelemetryRules
{
    public const double MaxSafeTemperature = 70.0;
    public const double MaxSafeVibration = 0.45;

    public static bool IsValid(TelemetryMessage msg, out string error)
    {
        if (string.IsNullOrWhiteSpace(msg.DeviceId))
        {
            error = "DeviceId is missing";
            return false;
        }
        if (msg.Temperature is < -50 or > 200)
        {
            error = $"Temperature out of range: {msg.Temperature}";
            return false;
        }
        if (msg.Vibration is < 0 or > 50)
        {
            error = $"Vibration out of range: {msg.Vibration}";
            return false;
        }
        error = "";
        return true;
    }

    public static IEnumerable<(string Message, double Value)> Evaluate(TelemetryMessage msg)
    {
        if (msg.Temperature > MaxSafeTemperature)
            yield return ($"High temperature: {msg.Temperature}", msg.Temperature);

        if (msg.Vibration > MaxSafeVibration)
            yield return ($"High vibration: {msg.Vibration}", msg.Vibration);
    }
}