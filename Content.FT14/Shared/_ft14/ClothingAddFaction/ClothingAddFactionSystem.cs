// #Cythisiax Added - ported from fork Content.Shared/Nyanotrasen/NPC/Systems/FactionSystem.Items.cs
// Ported as a standalone system instead of a partial of NpcFactionSystem, so Wizden's NpcFactionSystem.Initialize is not touched.
using Content.Shared._ft14.NPC.Components.Faction;
using Content.Shared.Clothing.Components;
using Content.Shared.Inventory.Events;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Content.Shared.PDA;
using Robust.Shared.Containers;
using Robust.Shared.Timing;
using Robust.Shared.Prototypes;

namespace Content.Shared._ft14.NPC.Systems;

/// <summary>
/// Adds the faction from <see cref="ClothingAddFactionComponent"/> to the wearer while the clothing is equipped.
/// </summary>
public sealed partial class ClothingAddFactionSystem : EntitySystem
{
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ClothingAddFactionComponent, GotEquippedEvent>(OnClothingEquipped);
        SubscribeLocalEvent<ClothingAddFactionComponent, GotUnequippedEvent>(OnClothingUnequipped);
        SubscribeLocalEvent<ClothingAddFactionComponent, EntGotInsertedIntoContainerMessage>(OnInsert);
        SubscribeLocalEvent<ClothingAddFactionComponent, EntGotRemovedFromContainerMessage>(OnEject);
    }

    private void OnClothingEquipped(EntityUid uid, ClothingAddFactionComponent component, GotEquippedEvent args)
    {
        if (!TryComp<ClothingComponent>(uid, out var clothing))
            return;

        if (!clothing.Slots.HasFlag(args.SlotFlags))
            return;

        if (!TryComp<NpcFactionMemberComponent>(args.EquipTarget, out var factionComponent))
            return;

        if (_npcFaction.IsMember((args.EquipTarget, factionComponent), component.Faction))
            return;

        component.IsActive = true;
        _npcFaction.AddFaction(args.EquipTarget, component.Faction);
        Dirty(uid, component);
    }

    private void OnClothingUnequipped(EntityUid uid, ClothingAddFactionComponent component, GotUnequippedEvent args)
    {
        if (!component.IsActive)
            return;

        component.IsActive = false;

        // #Cythisiax Fixed - the job's faction is applied after the ID is put on, so taking the ID off removed it
        // and left the player with no faction (issue 151)
        if (IsOwnFaction(args.EquipTarget, component.Faction))
            return;

        _npcFaction.RemoveFaction(args.EquipTarget, component.Faction);
        Dirty(uid, component);
    }

    /// <summary>
    /// An ID put into a PDA gives the PDA its faction. If the PDA is already worn, the wearer gets it right away,
    /// since no equip event fires for that.
    /// </summary>
    private void OnInsert(Entity<ClothingAddFactionComponent> ent, ref EntGotInsertedIntoContainerMessage args)
    {
        var pda = args.Container.Owner;
        if (_timing.ApplyingState || args.Container.ID != PdaComponent.PdaIdSlotId || !HasComp<PdaComponent>(pda))
            return;

        var pdaFaction = EnsureComp<ClothingAddFactionComponent>(pda);
        pdaFaction.Faction = ent.Comp.Faction;
        Dirty(pda, pdaFaction);

        if (!TryGetIdSlotWearer(pda, out var wearer)
            || !TryComp<NpcFactionMemberComponent>(wearer, out var member)
            || _npcFaction.IsMember((wearer, member), ent.Comp.Faction))
            return;

        pdaFaction.IsActive = true;
        _npcFaction.AddFaction(wearer, ent.Comp.Faction);
    }

    private void OnEject(Entity<ClothingAddFactionComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        var pda = args.Container.Owner;
        if (_timing.ApplyingState || args.Container.ID != PdaComponent.PdaIdSlotId || !TryComp<ClothingAddFactionComponent>(pda, out var pdaFaction))
            return;

        var faction = pdaFaction.Faction;
        var wasActive = pdaFaction.IsActive;
        pdaFaction.IsActive = false;
        pdaFaction.Faction = string.Empty;
        Dirty(pda, pdaFaction);

        if (wasActive && TryGetIdSlotWearer(pda, out var wearer) && !IsOwnFaction(wearer, faction))
            _npcFaction.RemoveFaction(wearer, faction);
    }

    private bool TryGetIdSlotWearer(EntityUid pda, out EntityUid wearer)
    {
        wearer = default;
        if (!_container.TryGetContainingContainer((pda, null, null), out var container) || container.ID != "id")
            return false;

        wearer = container.Owner;
        return true;
    }

    // #Cythisiax Added - whether the wearer has this faction without any clothing, from their job or species (issue 151)
    private bool IsOwnFaction(EntityUid wearer, ProtoId<NpcFactionPrototype> faction)
    {
        if (TryComp<F14OwnFactionsComponent>(wearer, out var own) && own.Factions.Contains(faction))
            return true;

        if (MetaData(wearer).EntityPrototype is not { } prototype
            || !prototype.TryComp<NpcFactionMemberComponent>(out var species, Factory))
            return false;

        var factions = species.Factions; // RA0002: read into a local, then call
        return factions.Contains(faction);
    }
}
