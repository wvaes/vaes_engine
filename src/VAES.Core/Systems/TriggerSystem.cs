using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Physics;

namespace VAES.Core.Systems;

public class TriggerSystem
{
    private HashSet<(int TriggerId, int EntityId)> _previousOverlaps = new();

    private readonly List<TriggerEvent> _events = new();

    public IReadOnlyList<TriggerEvent> Events => _events;

    public void Update(World world, BepuPhysicsSystem physicsSystem)
    {
        _events.Clear();

        HashSet<(int TriggerId, int EntityId)> currentOverlaps = new();

        foreach (Entity trigger in world.GetEntitiesWith<BoxCollider>())
        {
            BoxCollider collider = world.GetComponent<BoxCollider>(trigger);

            if (!collider.IsTrigger)
            {
                continue;
            }

            foreach (Entity entity in physicsSystem.GetOverlappingEntities(world, trigger))
            {
                var pair = (trigger.Id, entity.Id);

                currentOverlaps.Add(pair);

                TriggerEventType type = _previousOverlaps.Contains(pair)
                    ? TriggerEventType.Stay
                    : TriggerEventType.Enter;

                _events.Add(new TriggerEvent(trigger.Id, entity.Id, type));
            }
        }

        foreach (var pair in _previousOverlaps)
        {
            if (!currentOverlaps.Contains(pair))
            {
                _events.Add(new TriggerEvent(
                    pair.TriggerId,
                    pair.EntityId,
                    TriggerEventType.Exit));
            }
        }

        _previousOverlaps = currentOverlaps;
    }

    public void Reset()
    {
        _previousOverlaps.Clear();
        _events.Clear();
    }
}