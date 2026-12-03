using Api.Simulation;
using IotMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DeviceSimulatorService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DeviceSimulatorService>());
builder.Services.AddDbContext<IotDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// آخر قراءة لكل جهاز
app.MapGet("/api/devices", async (IotDbContext db) =>
{
    var latest = await db.Readings
        .GroupBy(r => r.DeviceId)
        .Select(g => g.OrderByDescending(r => r.Timestamp).First())
        .ToListAsync();

    return latest.Select(r => new ReadingDto(r.DeviceId, r.Temperature, r.Vibration, r.Timestamp));
});

// قراءات جهاز معين، مع فلتر زمني اختياري وحد أقصى للعدد
app.MapGet("/api/devices/{id}/readings",
    async (string id, DateTimeOffset? from, DateTimeOffset? to, int? limit, IotDbContext db) =>
{
    var query = db.Readings.Where(r => r.DeviceId == id);

    if (from is not null) query = query.Where(r => r.Timestamp >= from.Value.UtcDateTime);
    if (to is not null) query = query.Where(r => r.Timestamp <= to.Value.UtcDateTime);

    var take = Math.Clamp(limit ?? 100, 1, 1000);

    var items = await query
        .OrderByDescending(r => r.Timestamp)
        .Take(take)
        .Select(r => new ReadingDto(r.DeviceId, r.Temperature, r.Vibration, r.Timestamp))
        .ToListAsync();

    return Results.Ok(items);
});

// آخر التنبيهات
app.MapGet("/api/alerts", async (int? limit, IotDbContext db) =>
{
    var take = Math.Clamp(limit ?? 20, 1, 200);

    var items = await db.Alerts
        .OrderByDescending(a => a.Timestamp)
        .Take(take)
        .Select(a => new AlertDto(a.DeviceId, a.Message, a.Value, a.Timestamp))
        .ToListAsync();

    return Results.Ok(items);
});

// التحكم في الأجهزة المحاكاة
app.MapGet("/api/simulator/devices", (DeviceSimulatorService sim) =>
    sim.Devices.Select(d => new SimDeviceDto(d.Id, d.Running)));

app.MapPost("/api/simulator/devices/{id}/start", (string id, DeviceSimulatorService sim) =>
    sim.SetRunning(id, true) ? Results.Ok() : Results.NotFound());

app.MapPost("/api/simulator/devices/{id}/stop", (string id, DeviceSimulatorService sim) =>
    sim.SetRunning(id, false) ? Results.Ok() : Results.NotFound());

app.MapPost("/api/simulator/devices/{id}/fault", (string id, DeviceSimulatorService sim) =>
    sim.TriggerFault(id) ? Results.Ok() : Results.BadRequest("Unknown device or device is stopped"));

app.MapPost("/api/simulator/start-all", (DeviceSimulatorService sim) =>
{
    sim.SetAllRunning(true);
    return Results.Ok();
});

app.MapPost("/api/simulator/stop-all", (DeviceSimulatorService sim) =>
{
    sim.SetAllRunning(false);
    return Results.Ok();
});
app.Run();

record ReadingDto(string DeviceId, double Temperature, double Vibration, DateTime Timestamp);
record AlertDto(string DeviceId, string Message, double Value, DateTime Timestamp);
record SimDeviceDto(string Id, bool Running);