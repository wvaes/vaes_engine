namespace VAES.Core.Persistence;

public class WorldSaveData
{
    public List<EntitySaveData> Entities { get; set; } = new();
    public int Version { get; set; } = 1;
    public DateTime SavedAt { get; set; }
}