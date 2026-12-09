namespace VAES.Core.Components;

public class Combustible
{
    public float IgnitionTemperature { get; set; } = 300.0f;
    public float Fuel { get; set; } = 100.0f;
    public float BurnRate { get; set; } = 5.0f;
    public float HeatGenerationRate { get; set; } = 100.0f;
    public bool IsBurning { get; set; } = false;

}