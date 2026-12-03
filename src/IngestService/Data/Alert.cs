namespace IngestService.Data;

public class Alert
{
    public int Id { get; set; }
    public string DeviceId { get; set; } = "";
    public string Message { get; set; } = "";
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
}