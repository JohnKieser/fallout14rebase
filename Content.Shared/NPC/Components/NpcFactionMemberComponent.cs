using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.NPC.Components;

[RegisterComponent, NetworkedComponent, Access(typeof(NpcFactionSystem))]
public sealed partial class NpcFactionMemberComponent : Component
{
    /// <summary>
    /// Factions this entity is a part of.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<NpcFactionPrototype>> Factions = new();

    /// <summary>
    /// If false, removes elements from HostileFactions that match with Factions for the entity.
    /// Useful if you want to stack 2 factions onto an entity.
    /// Not the same as the prototype field, which does it for the entire faction.
    /// </summary>
    [DataField]
    public bool AllowSelfHate = false;

    /// <summary>
    /// If true, friendly factions can give orders to this NPC.
    /// </summary>
    [DataField]
    public bool FriendlyOrderable = false;

    /// <summary>
    /// Cached friendly factions.
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> FriendlyFactions = new();

    /// <summary>
    /// Cached hostile factions.
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> HostileFactions = new();

    /// <summary>
    /// Fallback factions that get added onto Factions if it gets empty.
    /// Removed if any other faction gets added. Persists on the component.
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> BaseFactions = new();

    /// <summary>
    /// Specific entities this one considers friendly, regardless of faction.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> ExceptionalFriendlies = new();

    /// <summary>
    /// Specific entities this one considers hostile, regardless of faction.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> ExceptionalHostiles = new();

    /// <summary>
    /// Specific entities this one ignores. Overrides friendly and hostile.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> ExceptionalIgnored = new();

    // /// <summary>
    // /// Used to add friendly factions in prototypes.
    // /// </summary>
    // [DataField, ViewVariables]
    // public HashSet<ProtoId<NpcFactionPrototype>>? AddFriendlyFactions;
    //
    // /// <summary>
    // /// Used to add hostile factions in prototypes.
    // /// </summary>
    // [DataField, ViewVariables]
    // public HashSet<ProtoId<NpcFactionPrototype>>? AddHostileFactions;
}
