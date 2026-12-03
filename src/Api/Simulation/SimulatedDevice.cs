namespace Api.Simulation;

public class SimulatedDevice
{
    public required string Id { get; init; }
    public required double BaseTemp { get; init; }
    public required double BaseVibration { get; init; }

    // fields (مش properties) عشان volatile: الحلقة والـ endpoints على threads مختلفة
    public volatile bool Running;
    public volatile bool FaultRequested;
}