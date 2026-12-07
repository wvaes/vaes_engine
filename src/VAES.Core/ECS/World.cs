using VAES.Core.Components;

namespace VAES.Core.ECS;

public class World
{
    private readonly List<Entity> _entities = new List<Entity>();
    public IReadOnlyList<Entity> Entities => _entities;
    private readonly Dictionary<Type, Dictionary<int, object>> _components = new (); //we use generics for all components we create in the future
    private int _nextEntityId = 1;

    public Entity CreateEntity()
    {
        Entity entity = new Entity(_nextEntityId);
        _nextEntityId++;
        _entities.Add(entity);
        return entity;
    }

    public void AddComponent<T>(Entity entity, T component) where T : class
    {
        Type componentType = typeof(T);
        if (!_components.ContainsKey(componentType))
        {
            _components.Add(componentType, new Dictionary<int, object>());
        }
        _components[componentType].Add(entity.Id, component);
    }

    public T GetComponent<T>(Entity entity) where T : class
    { 
        Type componentType = typeof(T);
        if (HasComponent<T>(entity))
        {
            return (T)_components[componentType][entity.Id];
        }

        throw new KeyNotFoundException($"Entity {entity.Id} has no {componentType.Name} component");
    }

    public IEnumerable<Entity> GetEntitiesWith<T>() where T : class
    {
        foreach (Entity entity in Entities)
        {
            if (HasComponent<T>(entity))
            {
                yield return entity;
            }
        }
    }
    public bool HasComponent<T>(Entity entity) where T : class
    {
        Type componentType = typeof(T);
        return _components.ContainsKey(componentType) && _components[componentType].ContainsKey(entity.Id);
    }
}