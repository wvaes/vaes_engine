using System.Text.Json;
using VAES.Core.ECS;

namespace VAES.Core.Persistence;

public class WorldSerializer
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        IncludeFields = true
    };

    public WorldSaveData LoadSaveData(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException();
        }

        string json = File.ReadAllText(filePath);
        WorldSaveData? worldSaveData = JsonSerializer.Deserialize<WorldSaveData>(json, _options);
        return worldSaveData ?? throw new InvalidDataException("Invalid world save data."); // ?? means if ... == null
    }
    
    public World RestoreWorld(WorldSaveData worldSaveData)
    {
        World world = new();
        foreach (EntitySaveData entitySaveData in worldSaveData.Entities)
        {
            Entity entity = world.CreateEntity(entitySaveData.Id);
            foreach (ComponentSaveData componentSaveData in entitySaveData.Components)
            {
                Type type = ComponentRegistry.GetComponentType(componentSaveData.Type);
                object? component = componentSaveData.Data.Deserialize(type, _options);
                if (component == null)
                {
                    throw new InvalidDataException("Component not found");
                }
                world.AddComponent(entity, type, component);
            }
        }

        return world;
    }

    public World Load(string filePath)
    {
        WorldSaveData worldSaveData = LoadSaveData(filePath);
        if (worldSaveData.Version != 1)
        {
            throw new InvalidDataException("Unsupported save version");
        }

        return RestoreWorld(worldSaveData);
    }

    public WorldSaveData CreateSaveData(World world)
    {
        WorldSaveData worldSaveDataData = new WorldSaveData()
        {
            SavedAt = DateTime.UtcNow
        };
        foreach (Entity entity in world.GetAllEntities())
        {
            EntitySaveData entitySaveData = new EntitySaveData()
            {
                Id = entity.Id,
            };

            foreach (var component in world.GetAllComponents(entity))
            {
                ComponentSaveData componentSaveData = new ComponentSaveData()
                {
                    Type = component.Key.Name,
                    Data = JsonSerializer.SerializeToElement(component.Value, component.Key, _options)
                };
                
                entitySaveData.Components.Add(componentSaveData);
            }
            worldSaveDataData.Entities.Add(entitySaveData);
        }

        return worldSaveDataData;
    }

    public void Save(World world, string filePath)
    {
        WorldSaveData worldSaveData = CreateSaveData(world);
        string json = JsonSerializer.Serialize(worldSaveData, _options);
        File.WriteAllText(filePath, json);
    }
}