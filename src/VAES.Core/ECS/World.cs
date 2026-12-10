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
    
    public IEnumerable<Entity> GetAllEntities()
    {
        return _entities.AsReadOnly();
    }
    
    public Dictionary<Type, object> GetAllComponents(Entity entity)
    {
        Dictionary<Type, object> components = new();
        foreach (var entry in _components)
        {
            if (entry.Value.ContainsKey(entity.Id))
            {
                components.Add(entry.Key, entry.Value[entity.Id]);
            }
        }

        return components;
    }
    
    public Entity CreateEntity(int id)
    {
        if (_entities.Any(entity => entity.Id == id))
        {
            throw new InvalidOperationException($"Entity {id} already exists");
        }

        Entity entity = new Entity(id);
        _entities.Add(entity);
        _nextEntityId = Math.Max(_nextEntityId, id + 1);

        return entity;
    }

    public void AddComponent(Entity entity, Type type, object component)
    {
        if (!type.IsInstanceOfType(component))
        {
            throw new ArgumentException("Component type mismatch.");
        }
        
        if (!_components.ContainsKey(type))
        {
            _components[type] = new Dictionary<int, object>();
        }
        
        _components[type].Add(entity.Id, component);
    }

    public void RemoveComponent(Entity entity, Type type)
    {
        if (_components.ContainsKey(type))
        {
            _components[type].Remove(entity.Id);
        }
    }

    public void DestroyEntity(Entity entity)
    {
        foreach (var components in _components.Values)
        {
            components.Remove(entity.Id);
        }

        _entities.Remove(entity);
    }
}