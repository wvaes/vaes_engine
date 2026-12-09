namespace VAES.Core.Components;

public class Moisture
{
    public float Level { get; set; } = 0.0f; // 0=dry, 1=wet
    public float DryingRate { get; set; } = 0.02f;
}