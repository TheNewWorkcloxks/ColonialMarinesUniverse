using Robust.Shared.GameStates;

namespace Content.Shared._RMC14.Item;

public sealed partial class ItemCamouflageComponent
{
    [DataField, AutoNetworkedField]
    public CamouflageType? CamouflageOverride;
}

public sealed partial class ItemCamouflageSystem
{
    public void SetCamouflage(Entity<ItemCamouflageComponent?> ent, CamouflageType camouflage)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        ent.Comp.CamouflageOverride = camouflage;
        Dirty(ent);
        _appearance.SetData(ent, ItemCamouflageVisuals.Camo, camouflage);
        if (ent.Comp.CamoNames != null && ent.Comp.CamoNames.TryGetValue(camouflage, out var name))
            _metaData.SetEntityName(ent, name);
        if (ent.Comp.CamoDescriptions != null && ent.Comp.CamoDescriptions.TryGetValue(camouflage, out var description))
            _metaData.SetEntityDescription(ent, description);
        if (ent.Comp.States != null && ent.Comp.States.TryGetValue(camouflage, out var state))
            _item.SetHeldPrefix(ent, state);
    }
}
