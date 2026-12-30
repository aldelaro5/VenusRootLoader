using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Leaves.MapEntities;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Registry;

// ReSharper disable CheckNamespace
// ReSharper disable UnusedMember.Global

namespace VenusRootLoader.Api;

public static partial class MapDialogues
{
    public static MapDialogueLeaf Get(string creatorId, string namedId, MapLeaf map) =>
        map.DialoguesRegistry.Get(creatorId, namedId);

    public static bool TryGet(string creatorId, string namedId, MapLeaf map, out MapDialogueLeaf? mapDialogue) =>
        map.DialoguesRegistry.TryGet(creatorId, namedId, out mapDialogue);

    public static MapDialogueLeaf GetFromBaseGame(string namedId, MapLeaf map) =>
        map.DialoguesRegistry.Get(Constants.BaseGameCreatorId, namedId);

    public static IReadOnlyCollection<MapDialogueLeaf> GetAll(MapLeaf map) =>
        map.DialoguesRegistry.GetAll();
}

public static partial class MapEntities
{
    public static MapEntityLeaf Get(string creatorId, string namedId, MapLeaf map) =>
        map.EntitiesRegistry.Get(creatorId, namedId);

    public static bool TryGet(string creatorId, string namedId, MapLeaf map, out MapEntityLeaf? mapEntityLeaf) =>
        map.EntitiesRegistry.TryGet(creatorId, namedId, out mapEntityLeaf);

    public static MapEntityLeaf GetFromBaseGame(string namedId, MapLeaf map) =>
        map.EntitiesRegistry.Get(Constants.BaseGameCreatorId, namedId);

    public static IReadOnlyCollection<MapEntityLeaf> GetAll(MapLeaf map) =>
        map.EntitiesRegistry.GetAll();
}

public partial class Venus
{
    // These registry methods are too specialized to be source generated

    public EnemyLeaf RegisterSpyableEnemy(
        string namedId,
        Branch<AnimIdLeaf> entityAnimId,
        IAssetLoader<Sprite> portraitSprite,
        MainManager.Enemies? orderAfterInBestiary,
        int orderPriorityInBestiary)
    {
        EnemyLeaf enemyLeaf = RegistryResolver.ResolveWithOrdering<EnemyLeaf>().RegisterNewWithOrdering(
            BudId,
            namedId,
            (int?)orderAfterInBestiary,
            orderPriorityInBestiary);
        enemyLeaf.CanBeSpied = true;
        enemyLeaf.EntityAnimId = entityAnimId;
        enemyLeaf.PortraitSprite = portraitSprite;
        return enemyLeaf;
    }

    public EnemyLeaf RegisterNonSpyableEnemy(
        string namedId,
        Branch<AnimIdLeaf> entityAnimId)
    {
        EnemyLeaf enemyLeaf = RegistryResolver.Resolve<EnemyLeaf>().RegisterNew(BudId, namedId);
        enemyLeaf.CanBeSpied = false;
        enemyLeaf.EntityAnimId = entityAnimId;
        return enemyLeaf;
    }

    public SpyCardLeaf RegisterSpyCard(
        string namedId,
        Branch<EnemyLeaf> enemy,
        int tpCost,
        CardGame.Type type,
        MainManager.Enemies? orderAfter,
        int orderPriority)
    {
        IOrderedLeavesRegistry<SpyCardLeaf> orderedLeavesRegistry = RegistryResolver.ResolveWithOrdering<SpyCardLeaf>();
        int? gameIdOrderAfter;
        if (orderAfter is not null)
        {
            gameIdOrderAfter = orderedLeavesRegistry.Registry
                .OrderBy(l => l.GameId)
                .First(l => l.Enemy.Resolve().GameId == (int)orderAfter).GameId;
        }
        else
        {
            gameIdOrderAfter = null;
        }

        SpyCardLeaf leaf = orderedLeavesRegistry.RegisterNewWithOrdering(
            namedId,
            BudId,
            gameIdOrderAfter,
            orderPriority);
        leaf.InitializeFromNew(enemy, tpCost, type);
        return leaf;
    }

    public MapDialogueLeaf RegisterMapDialogue(string namedId, MapLeaf map)
    {
        MapDialogueLeaf mapDialogueLeaf = map.DialoguesRegistry.RegisterNew(BudId, namedId);
        mapDialogueLeaf.Map = map;
        return mapDialogueLeaf;
    }
}