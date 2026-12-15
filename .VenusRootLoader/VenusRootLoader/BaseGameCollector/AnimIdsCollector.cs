using Microsoft.Extensions.Logging;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Patching.Resources.TextAssetPatchers.Parsers;
using VenusRootLoader.Registry;
using VenusRootLoader.Unity.AssetLoading;
using VenusRootLoader.Unity.SerializedAssets;
using VenusRootLoader.Utility;

namespace VenusRootLoader.BaseGameCollector;

internal sealed class AnimIdsCollector : IBaseGameCollector
{
    private readonly string[] _animIdsData = RootCollector.ReadTextAssetLines(ResourcesPaths.DataAnimIdsPath);

    private readonly string[] _animIdNamedIds = Enum.GetNames(typeof(MainManager.AnimIDs)).ToArray();

    private readonly ISerializedAssetsManager _serializedAssetsManager;
    private readonly ILogger<AnimIdsCollector> _logger;
    private readonly ILeavesRegistry<AnimIdLeaf> _animIdsRegistry;
    private readonly ITextAssetParser<AnimIdLeaf> _animIdTextAssetParser;

    public AnimIdsCollector(
        ISerializedAssetsManager serializedAssetsManager,
        ILogger<AnimIdsCollector> logger,
        ILeavesRegistry<AnimIdLeaf> animIdsRegistry,
        ITextAssetParser<AnimIdLeaf> animIdTextAssetParser)
    {
        _serializedAssetsManager = serializedAssetsManager;
        _logger = logger;
        _animIdsRegistry = animIdsRegistry;
        _animIdTextAssetParser = animIdTextAssetParser;
    }

    public void CollectBaseGameData()
    {
        for (int i = 0; i < _animIdNamedIds.Length; i++)
        {
            AnimIdLeaf animIdLeaf = _animIdsRegistry.RegisterExisting(i, _animIdNamedIds[i]);
            _animIdTextAssetParser.FromTextAssetSerializedString(
                ResourcesPaths.DataAnimIdsPath,
                _animIdsData[i],
                animIdLeaf);

            string controllerResourcesPath = $"animationcontrollers/{animIdLeaf.NamedId}/{animIdLeaf.NamedId}";
            // This base game animId happens to have its controller in resources, but it shouldn't be seen as having one
            // because it's an object so its controller must come from its own prefab and never resources loaded.
            if (animIdLeaf.NamedId != nameof(MainManager.AnimIDs.FlyTrapPlatform)
                && _serializedAssetsManager.ResourcesPathIdByResourcesPath.TryGetValue(
                    controllerResourcesPath,
                    out List<long> controllerPathId))
            {
                animIdLeaf.DefaultAnimatorController = _serializedAssetsManager.ReadAnimIdControllerFromSerialized(
                    _serializedAssetsManager.ResourcesAssetsFileInstance,
                    controllerPathId[0]);
            }

            string modelPrefabResourcesPath =
                $"{ResourcesPaths.RootPrefabsPathPrefix}{ResourcesPaths.PrefabsObjectsDirectory}/{animIdLeaf.NamedId}";
            // This base game animId has an unused model prefab and it's actually a regular animated sprite animId so we
            // need to have the leaf not see it.
            if (animIdLeaf.NamedId != nameof(MainManager.AnimIDs.DeadLanderA)
                && _serializedAssetsManager.ObjectPrefabsResourcesPaths.Contains(modelPrefabResourcesPath))
            {
                animIdLeaf.ModelPrefabLoader = new AssetLoaderFromResources<GameObject>(modelPrefabResourcesPath);
            }

            // The base game has logic in EntityControl.CheckSpecialID that forces shadows off for all object animIds. This
            // causes problems for RollingRock and is the only reason it's not an Object when it should have been. To
            // make things more consistent, we will simulate this logic at the leaves, but patch it out in a patcher so
            // buds can decide if they want shadows or not for any object animIds.
            if (animIdLeaf.Object)
                animIdLeaf.HasShadow = animIdLeaf.NamedId == nameof(MainManager.AnimIDs.RollingRock);

            // These should have been Objects, if the change has bad effects, the patcher will fix those.
            if (animIdLeaf.NamedId is nameof(MainManager.AnimIDs.RollingRock)
                or nameof(MainManager.AnimIDs.Submarine)
                or nameof(MainManager.AnimIDs.CoilyVine)
                or nameof(MainManager.AnimIDs.CrystalBerry))
            {
                animIdLeaf.Object = true;
                animIdLeaf.IsModelEntity = false;
            }

            if (animIdLeaf.Object)
                animIdLeaf.DefaultAnimatorController = null;
        }

        RootCollector.LogCollectedAmount(_logger, _animIdsRegistry, _animIdNamedIds.Length);
    }
}