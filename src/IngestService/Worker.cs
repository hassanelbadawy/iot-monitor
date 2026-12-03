using MQTTnet;
namespace IngestService;
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();

        // بيتنفذ كل ما توصل رسالة جديدة
        client.ApplicationMessageReceivedAsync += e =>
        {
            var topic = e.ApplicationMessage.Topic;
            var payload = e.ApplicationMessage.ConvertPayloadToString();
            _logger.LogInformation("Received on {Topic}: {Payload}", topic, payload);
            return Task.CompletedTask;
        };

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer("localhost", 1883)
            .WithClientId("ingest-service")
            .Build();

        await client.ConnectAsync(options, stoppingToken);
        _logger.LogInformation("Connected to broker");

        // + معناها أي deviceId
        var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic("factory/+/telemetry"))
            .Build();

        await client.SubscribeAsync(subscribeOptions, stoppingToken);
        _logger.LogInformation("Subscribed to factory/+/telemetry");

        // الخدمة تفضل شغّالة لحد ما تتوقف
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }

        await client.DisconnectAsync();
    }
}