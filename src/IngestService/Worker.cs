using System.Text.Json;
using IngestService.Data;
using MQTTnet;

namespace IngestService;

public class Worker : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<Worker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public Worker(ILogger<Worker> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();

        client.ApplicationMessageReceivedAsync += async e =>
        {
            try
            {
                var payload = e.ApplicationMessage.ConvertPayloadToString();
                await HandleMessageAsync(payload, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message");
            }
        };

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer("localhost", 1883)
            .WithClientId("ingest-service")
            .Build();

        await client.ConnectAsync(options, stoppingToken);
        _logger.LogInformation("Connected to broker");

        var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic("factory/+/telemetry"))
            .Build();

        await client.SubscribeAsync(subscribeOptions, stoppingToken);
        _logger.LogInformation("Subscribed to factory/+/telemetry");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }

        await client.DisconnectAsync();
    }

    private async Task HandleMessageAsync(string payload, CancellationToken ct)
    {
        TelemetryMessage? msg;
        try
        {
            msg = JsonSerializer.Deserialize<TelemetryMessage>(payload, JsonOptions);
        }
        catch (JsonException)
        {
            _logger.LogWarning("Invalid JSON ignored: {Payload}", payload);
            return;
        }

        if (msg is null)
        {
            _logger.LogWarning("Empty telemetry message ignored");
            return;
        }

        if (!TelemetryRules.IsValid(msg, out var error))
        {
            _logger.LogWarning("Invalid telemetry ignored: {Error}", error);
            return;
        }

        var timestamp = DateTime.SpecifyKind(msg.Timestamp, DateTimeKind.Utc);

        // الـ Worker بيعيش طول الوقت، فبنعمل scope جديد لكل رسالة عشان الـ DbContext
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IotDbContext>();

        db.Readings.Add(new Reading
        {
            DeviceId = msg.DeviceId,
            Temperature = msg.Temperature,
            Vibration = msg.Vibration,
            Timestamp = timestamp
        });

        foreach (var (message, value) in TelemetryRules.Evaluate(msg))
        {
            db.Alerts.Add(new Alert
            {
                DeviceId = msg.DeviceId,
                Message = message,
                Value = value,
                Timestamp = timestamp
            });
            _logger.LogWarning("ALERT [{Device}] {Message}", msg.DeviceId, message);
        }

        await db.SaveChangesAsync(ct);
    }
}