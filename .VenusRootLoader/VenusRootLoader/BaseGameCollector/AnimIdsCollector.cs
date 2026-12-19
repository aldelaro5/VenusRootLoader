using CommunityToolkit.Diagnostics;
using Microsoft.Extensions.Logging;
using MonoMod.Cil;
using MonoMod.Utils;
using System.Reflection;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Leaves.AnimIdRendering;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;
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
        Dictionary<string, AssetLoaderFromResources<Sprite>> singleSpriteAnimIdStartingSpriteLoaders = [];

        MethodInfo checkSpecialIdMethod = typeof(EntityControl).MethodByName(nameof(EntityControl.CheckSpecialID))!;
        using DynamicMethodDefinition dmd = new(checkSpecialIdMethod);
        ILContext context = new(dmd.Definition);
        context.Invoke(ctx =>
        {
            ILCursor cursor = new(ctx);

            ILLabel[] artifactLabels = [];
            cursor.GotoNext(x => x.MatchSwitch(out artifactLabels!));
            int firstAnimId = 0;
            cursor.GotoPrev(x => x.MatchLdcI4(out firstAnimId));

            for (int i = 0; i < artifactLabels.Length; i++)
            {
                MainManager.AnimIDs animId = (MainManager.AnimIDs)(firstAnimId + i);
                cursor.GotoLabel(artifactLabels[i]);
                string resourcesPath = "";
                cursor.GotoNext(x => x.MatchLdstr(out resourcesPath!));
                int arrayIndex = 0;
                cursor.GotoNext(x => x.MatchLdcI4(out arrayIndex));
                singleSpriteAnimIdStartingSpriteLoaders[animId.ToString()] = new(resourcesPath, arrayIndex);
            }
        });

        for (int i = 0; i < _animIdNamedIds.Length; i++)
        {
            AnimIdLeaf animIdLeaf = _animIdsRegistry.RegisterExisting(i, _animIdNamedIds[i]);
            if (singleSpriteAnimIdStartingSpriteLoaders.TryGetValue(
                    animIdLeaf.NamedId,
                    out AssetLoaderFromResources<Sprite> spriteLoader))
            {
                animIdLeaf.RenderingScheme = new AnimIdStaticSpriteRendering(spriteLoader);
            }
            else
            {
                // The controller and model prefab will be assigned later.
                animIdLeaf.RenderingScheme = new AnimIdStandardRendering(null, null);
            }

            _animIdTextAssetParser.FromTextAssetSerializedString(
                ResourcesPaths.DataAnimIdsPath,
                _animIdsData[i],
                animIdLeaf);

            AnimIdController? controller = null;
            IAssetLoader<GameObject>? modelPrefabLoader = null;

            string controllerResourcesPath = $"animationcontrollers/{animIdLeaf.NamedId}/{animIdLeaf.NamedId}";
            // This base game animId happens to have its controller in resources, but it shouldn't be seen as having one
            // because it's an object so its controller must come from its own prefab and never resources loaded.
            if (animIdLeaf.NamedId != nameof(MainManager.AnimIDs.FlyTrapPlatform)
                && _serializedAssetsManager.ResourcesPathIdByResourcesPath.TryGetValue(
                    controllerResourcesPath,
                    out List<long> controllerPathId))
            {
                controller = _serializedAssetsManager.ReadAnimIdControllerFromSerialized(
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
                modelPrefabLoader = new AssetLoaderFromResources<GameObject>(modelPrefabResourcesPath);
            }

            // The base game has logic in EntityControl.CheckSpecialID that forces shadows off for all object animIds. This
            // causes problems for RollingRock and is the only reason it's not an Object when it should have been. To
            // make things more consistent, we will simulate this logic at the leaves, but patch it out in a patcher so
            // buds can decide if they want shadows or not for any object animIds.
            if (animIdLeaf.OriginalObject)
                animIdLeaf.HasShadow = animIdLeaf.NamedId == nameof(MainManager.AnimIDs.RollingRock);

            // These should have been Objects so we change them to be object. if the change would have had bad effects,
            // the patcher will fix those.
            if (animIdLeaf.NamedId is nameof(MainManager.AnimIDs.RollingRock)
                or nameof(MainManager.AnimIDs.Submarine)
                or nameof(MainManager.AnimIDs.CoilyVine)
                or nameof(MainManager.AnimIDs.CrystalBerry)
                or nameof(MainManager.AnimIDs.WindUp))
            {
                animIdLeaf.OriginalObject = true;
                animIdLeaf.OriginalIsModel = false;
            }

            // This base game animId has back animstates, but isn't actually checked in UpdateSprite so it's in practice
            // disabled. We should honor the base game, but let buds change it.
            if (animIdLeaf.NamedId == nameof(MainManager.AnimIDs.MadeleineButler))
                animIdLeaf.RenderingScheme.ForceDisableBackAnimstateVariants = true;

            if (animIdLeaf.RenderingScheme is AnimIdStaticSpriteRendering)
                continue;

            switch (animIdLeaf)
            {
                case { OriginalObject: false, OriginalIsModel: false }:
                    animIdLeaf.RenderingScheme.DefaultAnimatorController = controller;
                    animIdLeaf.RenderingScheme.ModelPrefabLoader = null;
                    break;
                case { OriginalObject: false, OriginalIsModel: true }:
                    if (modelPrefabLoader is null || controller is null)
                    {
                        ThrowHelper.ThrowNotSupportedException(
                            "An ismodel animId had its controller or model null which is not expected.");
                    }

                    animIdLeaf.RenderingScheme.DefaultAnimatorController = controller;
                    animIdLeaf.RenderingScheme.ModelPrefabLoader = modelPrefabLoader;
                    break;
                case { OriginalObject: true, OriginalIsModel: false }:
                    animIdLeaf.RenderingScheme.DefaultAnimatorController = null;
                    animIdLeaf.RenderingScheme.ModelPrefabLoader = modelPrefabLoader;
                    break;
                case { OriginalObject: true, OriginalIsModel: true }:
                    ThrowHelper.ThrowNotSupportedException("An animId was both ismodel and object which is invalid.");
                    break;
            }
        }

        RootCollector.LogCollectedAmount(_logger, _animIdsRegistry, _animIdNamedIds.Length);
    }
}