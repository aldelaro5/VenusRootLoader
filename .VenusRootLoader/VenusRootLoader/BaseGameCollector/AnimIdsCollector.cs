using Microsoft.Extensions.Logging;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Patching.Resources.TextAssetPatchers.Parsers;
using VenusRootLoader.Registry;
using VenusRootLoader.Unity;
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
            if (!_serializedAssetsManager.ResourcesPathIdByResourcesPath.TryGetValue(
                    controllerResourcesPath,
                    out List<long> controllerPathId))
            {
                continue;
            }

            animIdLeaf.DefaultAnimatorController = _serializedAssetsManager.ReadControllerFromSerialized(
                _serializedAssetsManager.ResourcesAssetsFileInstance,
                controllerPathId[0]);
        }

        RootCollector.LogCollectedAmount(_logger, _animIdsRegistry, _animIdNamedIds.Length);
    }
}