using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;

namespace Content.Shared.NPC.Prototypes;

/// <summary>
/// Contains data about this faction's relations with other factions.
/// </summary>
[Prototype, TypeSerializer]
public sealed partial class NpcFactionPrototype : IPrototype, IInheritingPrototype, ITypeReader<NpcFactionPrototype, MappingDataNode>
{
    [Dependency] private IPrototypeManager _proto = default!;

    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<NpcFactionPrototype>))]
    public string[]? Parents { get; private set; }

    [NeverPushInheritance]
    [AbstractDataField]
    public bool Abstract { get; private set; }

    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// If true, friendly factions are removed from hostile. Otherwise hostile factions are removed from friendly.
    /// </summary>
    [DataField]
    public bool FriendlyOverwrites = true;

    /// <summary>
    /// If false, a faction can't be hostile to itself.
    /// </summary>
    [DataField]
    public bool AllowSelfHate = false;

    /// <summary>
    /// Fallback factions for an entity that has no other factions.
    /// </summary>
    [DataField, AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> BaseFactions = new();

    [DataField, AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> Friendly = new();

    [DataField, AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> Hostile = new();
    /// <summary>
    /// This is what applies the configurable yaml rules such as friendlies overwriting hostiles.
    /// </summary>
    public NpcFactionPrototype Read(
        ISerializationManager serializationManager,
        MappingDataNode node,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null,
        ISerializationManager.InstantiationDelegate<NpcFactionPrototype>? instanceProvider = null)
    {
        var parents = node.ContainsKey("parent")
            ? serializationManager.ReadArray<string>(node.Get<DataNode>("parent"), hookCtx, notNullableOverride: true)
            : null;

        var friends = node.ContainsKey("friendly")
            ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("friendly"), notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();
        var hostiles = node.ContainsKey("hostile")
            ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("hostile"), notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();
        var baseFactions = node.ContainsKey("baseFactions")
            ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("baseFactions"), notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();

        var isAbstract = node.ContainsKey("abstract") && node.Get<ValueDataNode>("abstract").AsBool();
        var friendlyOverwrites = !node.ContainsKey("friendlyOverwrites") || node.Get<ValueDataNode>("friendlyOverwrites").AsBool();
        var selfHate = node.ContainsKey("allowSelfHate") && node.Get<ValueDataNode>("allowSelfHate").AsBool();
        var id = node.Get<ValueDataNode>("id").Value;

        if (!selfHate)
            hostiles.Remove(id);

        if (friendlyOverwrites)
        {
            foreach (var friend in friends)
                hostiles.Remove(friend);
        }
        else
        {
            foreach (var hostile in hostiles)
                friends.Remove(hostile);
        }
        // _proto.Index()
        // var proto = _proto.Index<NpcFactionPrototype>(id);
        // proto.Hostile = hostiles;
        // proto.Friendly = friends;
        // proto.BaseFactions = baseFactions;
        // proto.Parents = parents;
        // proto.Abstract = isAbstract;
        // proto.FriendlyOverwrites = friendlyOverwrites;
        // proto.AllowSelfHate = selfHate;
        // proto.ID = id;
        // return proto;
#pragma warning disable RA0039
        return new NpcFactionPrototype
        {
            Parents = parents,
            Abstract = isAbstract,
            ID = id,
            FriendlyOverwrites = friendlyOverwrites,
            AllowSelfHate = selfHate,
            BaseFactions = baseFactions,
            Friendly = friends,
            Hostile = hostiles,
        };
#pragma warning restore RA0039
    }

    public ValidationNode Validate(ISerializationManager serializationManager,
        MappingDataNode node,
        IDependencyCollection dependencies,
        ISerializationContext? context = null)
    {
        if (!node.TryGetValue("id", out var idNode))
            return new ErrorNode(node, $"{nameof(NpcFactionPrototype)} doesnt have an id");

        var id = ((ValueDataNode) idNode).Value;
        if (_proto.TryGetKindFrom<NpcFactionPrototype>(out _) && _proto.HasMapping<NpcFactionPrototype>(id))
            return new ValidatedValueNode(node);

        return new ErrorNode(node, $"No {nameof(NpcFactionPrototype)} with id {id} found ");
    }
}

/// <summary>
/// Cached data for the faction prototype. Is modified at runtime, whereas the prototype is not.
/// </summary>
public record struct FactionData
{
    [ViewVariables]
    public bool AllowSelfHate;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> BaseFactions;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> Friendly;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> Hostile;
}
