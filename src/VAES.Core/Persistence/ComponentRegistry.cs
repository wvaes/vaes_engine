using VAES.Core.Components;

namespace VAES.Core.Persistence;

public class ComponentRegistry
{
    private static readonly Dictionary<string, Type> _types = new()
    {
        { nameof(Transform), typeof(Transform) },
        { nameof(Velocity), typeof(Velocity) },
        { nameof(Renderable), typeof(Renderable) },
        { nameof(RigidBody), typeof(RigidBody) },
        { nameof(BoxCollider), typeof(BoxCollider) },
        { nameof(Temperature), typeof(Temperature) },
        { nameof(Combustible), typeof(Combustible) },
        { nameof(Moisture), typeof(Moisture) },
        { nameof(Water), typeof(Water) },
        { nameof(Npc), typeof(Npc) },
        { nameof(Player), typeof(Player) },
        { nameof(CharacterController), typeof(CharacterController) }
        
    };

    public static Type GetComponentType(string name)
    {
        if (_types.TryGetValue(name, out Type? type))
        {
            return type;
        }

        throw new InvalidDataException($"Unknown component type: {name}");
    }

    public static IEnumerable<Type> GetComponentTypes()
    {
        return _types.Values;
    }
}