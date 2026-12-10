namespace VAES.Core.Components;

public class Npc
{
    public float MovementSpeed { get; set; } = 2.0f;
    public float DetectionRadius { get; set; } = 5.0f;
    public float DangerTemperature { get; set; } = 100.0f;
    public NpcState State { get; set; } = NpcState.Idle;
    public float StateTimer { get; set; } = 0.0f;
    public float ObstacleDetectionDistance { get; set; } = 2.0f;
    public bool ObstacleAvoidanceEnabled { get; set; } = true;
}