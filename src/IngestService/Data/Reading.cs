namespace IngestService.Data;

public class Reading
{
    public int Id { get; set; }
    public string DeviceId { get; set; } = "";
    public double Temperature { get; set; }
    public double Vibration { get; set; }
    public DateTime Timestamp { get; set; }
}