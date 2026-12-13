using VAES.Core.Components;

namespace VAES.Core.ECS;

public static class ComponentDependencies
{
    private static readonly Dictionary<Type, Type[]> _dependencies = new()
    {
        { typeof(Renderable), new[] { typeof(Transform) } },
        { typeof(Velocity), new[] { typeof(Transform) } },
        { typeof(RigidBody), new[] { typeof(Transform), typeof(Velocity), typeof(BoxCollider) } },
        { typeof(BoxCollider), new[] { typeof(Transform) } },
        { typeof(Npc), new[] { typeof(CharacterController) } },
        { typeof(Combustible), new[] { typeof(Temperature) } },
        { typeof(Water), new[] { typeof(Transform), typeof(BoxCollider) } },
        { typeof(CharacterController), new[] { typeof(RigidBody) } },
        { typeof(Player), new[] { typeof(CharacterController) } }
    };

    public static Type[] GetDependencies(Type type)
    {
        if (_dependencies.TryGetValue(type, out Type[]? dependencies))
        {
            return dependencies;
        }

        return Array.Empty<Type>();
    }

    public static bool Requires(Type componentType, Type requiredType)
    {
        return GetDependencies(componentType).Contains(requiredType);
    }

    public static IEnumerable<Type> GetDependents(World world, Entity entity, Type type)
    {
        foreach (Type componentType in world.GetAllComponents(entity).Keys)
        {
            if (Requires(componentType, type))
            {
                yield return componentType;
            }
        }
    }
}