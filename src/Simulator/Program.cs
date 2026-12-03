using System.Text.Json;
using MQTTnet;
using Simulator;

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

// Ctrl+C بيوقف البرنامج بشكل نضيف بدل ما يقفل فجأة
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

// الاتصال بالـ Broker
var factory = new MqttClientFactory();
using var client = factory.CreateMqttClient();
var options = new MqttClientOptionsBuilder()
    .WithTcpServer("localhost", 1883)
    .WithClientId("simulator")
    .Build();
await client.ConnectAsync(options);
Console.WriteLine("Connected to broker. Press Ctrl+C to stop.");

// الأجهزة: الاسم، الحرارة الأساسية، الاهتزاز الأساسي
var devices = new (string Id, double BaseTemp, double BaseVibration)[]
{
    ("motor-1", 65.0, 0.3),
    ("pump-2",  55.0, 0.2),
    ("fan-3",   45.0, 0.1),
};

// الحلقة الرئيسية: كل جهاز يبعت قراءة كل ثانيتين
while (!cts.IsCancellationRequested)
{
    foreach (var d in devices)
    {
        var reading = GenerateReading(d.Id, d.BaseTemp, d.BaseVibration);
        var json = JsonSerializer.Serialize(reading, jsonOptions);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"factory/{d.Id}/telemetry")
            .WithPayload(json)
            .Build();

        await client.PublishAsync(message);
        Console.WriteLine($"[{d.Id}] {json}");
    }

    try
    {
        await Task.Delay(2000, cts.Token);
    }
    catch (OperationCanceledException)
    {
        break;
    }
}

await client.DisconnectAsync();
Console.WriteLine("Stopped.");

// توليد قراءة واقعية لجهاز، وفيها احتمال 2% لعطل
static Reading GenerateReading(string deviceId, double baseTemp, double baseVibration)
{
    var temp = baseTemp + (Random.Shared.NextDouble() - 0.5) * 4;
    var vib = baseVibration + (Random.Shared.NextDouble() - 0.5) * 0.1;

    // عطل نادر: حرارة واهتزاز عاليين
    if (Random.Shared.NextDouble() < 0.02)
    {
        temp += 30;
        vib *= 5;
    }

    return new Reading(deviceId, Math.Round(temp, 1), Math.Round(vib, 2), DateTime.UtcNow);
}