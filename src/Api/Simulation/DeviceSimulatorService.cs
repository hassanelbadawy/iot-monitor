using System.Text.Json;
using MQTTnet;

namespace Api.Simulation;

internal record Telemetry(string DeviceId, double Temperature, double Vibration, DateTime Timestamp);

public class DeviceSimulatorService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ILogger<DeviceSimulatorService> _logger;
    private readonly IConfiguration _config;

    private readonly Dictionary<string, SimulatedDevice> _devices = new[]
    {
        new SimulatedDevice { Id = "motor-1", BaseTemp = 65.0, BaseVibration = 0.3 },
        new SimulatedDevice { Id = "pump-2",  BaseTemp = 55.0, BaseVibration = 0.2 },
        new SimulatedDevice { Id = "fan-3",   BaseTemp = 45.0, BaseVibration = 0.1 },
    }.ToDictionary(d => d.Id);

    public DeviceSimulatorService(ILogger<DeviceSimulatorService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    public IReadOnlyCollection<SimulatedDevice> Devices => _devices.Values;

    public bool SetRunning(string id, bool running)
    {
        if (!_devices.TryGetValue(id, out var device)) return false;
        device.Running = running;
        return true;
    }

    public void SetAllRunning(bool running)
    {
        foreach (var device in _devices.Values) device.Running = running;
    }

    // عطل يدوي: يشتغل بس لو الجهاز شغّال
    public bool TriggerFault(string id)
    {
        if (!_devices.TryGetValue(id, out var device) || !device.Running) return false;
        device.FaultRequested = true;
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host = _config["Mqtt:Host"] ?? "localhost";
        var port = _config.GetValue<int?>("Mqtt:Port") ?? 1883;

        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, port)
            .WithClientId("api-simulator")
            .Build();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    await client.ConnectAsync(options, stoppingToken);
                    _logger.LogInformation("Simulator connected to MQTT broker");
                }

                foreach (var device in _devices.Values.Where(d => d.Running))
                {
                    var json = JsonSerializer.Serialize(Generate(device), JsonOptions);
                    var message = new MqttApplicationMessageBuilder()
                        .WithTopic($"factory/{device.Id}/telemetry")
                        .WithPayload(json)
                        .Build();
                    await client.PublishAsync(message, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Simulator MQTT error: {Message}", ex.Message);
            }

            try
            {
                await Task.Delay(2000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        if (client.IsConnected) await client.DisconnectAsync();
    }

    private static Telemetry Generate(SimulatedDevice d)
    {
        var temp = d.BaseTemp + (Random.Shared.NextDouble() - 0.5) * 4;
        var vib = d.BaseVibration + (Random.Shared.NextDouble() - 0.5) * 0.1;

        var fault = d.FaultRequested || Random.Shared.NextDouble() < 0.02;
        d.FaultRequested = false;
        if (fault)
        {
            temp += 30;
            vib *= 5;
        }

        return new Telemetry(d.Id, Math.Round(temp, 1), Math.Round(vib, 2), DateTime.UtcNow);
    }
}