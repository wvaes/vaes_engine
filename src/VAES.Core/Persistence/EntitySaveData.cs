namespace VAES.Core.Persistence;

public class EntitySaveData
{
    public int Id { get; set; }
    public List<ComponentSaveData> Components { get; set; } = new();
}