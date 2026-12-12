using UnityEngine;
using VenusRootLoader.LeavesInternals;
using VenusRootLoader.Registry;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves.MapEntities.Objects.CuttableGrasses;

public sealed class CuttableGrassWithItemDropsMapEntityLeaf : CuttableGrassMapEntityLeaf
{
    internal CuttableGrassWithItemDropsMapEntityLeaf(int gameId, string creatorId, string namedId)
        : base(gameId, creatorId, namedId)
    {
        _itemsDroppedWhenCut = new(
            InternalVectorData,
            0,
            x => new(new(x?.Resolve().GameId ?? -1, x is null ? 1 : 0, 0)));
    }

    private readonly ListRefWrapper<Branch<ItemLeaf>?, Vector3> _itemsDroppedWhenCut;
    public IList<Branch<ItemLeaf>?> ItemsDroppedWhenCut => _itemsDroppedWhenCut;

    public Branch<FlagLeaf>? FlagSetToTrueWhenCutOrCollectingDroppedItem
    {
        get;
        set
        {
            InternalActivationFlagId = value?.Resolve().GameId ?? -1;
            field = value;
        }
    }

    [MapEntityInitializeFromNew]
    internal void InitializeFromNew(
        Vector3 startingPosition,
        Branch<CuttableGrassLeaf> grass,
        IList<Branch<ItemLeaf>?> itemsDroppedWhenCut)
    {
        base.InitializeFromNew(startingPosition, grass);
        InternalData.Add(new(-1));
        foreach (Branch<ItemLeaf>? item in itemsDroppedWhenCut)
            ItemsDroppedWhenCut.Add(item);
    }

    internal override void InitializeFromExisting()
    {
        base.InitializeFromExisting();
        ILeavesRegistry<ItemLeaf> itemsRegistry = RegistryResolver.Resolve<ItemLeaf>();
        ILeavesRegistry<FlagLeaf> flagsRegistry = RegistryResolver.Resolve<FlagLeaf>();

        _itemsDroppedWhenCut.SynchronizeFromExistingData(
            InternalVectorData
                .Select(v => v.Value.x < 0
                    ? null
                    : new Branch<ItemLeaf>(itemsRegistry.GetByGameId((int)v.Value.x)))
                .ToList());

        if (InternalActivationFlagId >= 0)
            FlagSetToTrueWhenCutOrCollectingDroppedItem = new(flagsRegistry.GetByGameId(InternalActivationFlagId));
    }
}