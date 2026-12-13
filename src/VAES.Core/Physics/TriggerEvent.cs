namespace VAES.Core.Physics;

public readonly record struct TriggerEvent(
    int TriggerId,
    int EntityId,
    TriggerEventType Type);