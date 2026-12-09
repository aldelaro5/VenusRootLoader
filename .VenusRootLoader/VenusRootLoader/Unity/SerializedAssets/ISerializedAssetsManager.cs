using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Unity.SerializedAssets;

internal interface ISerializedAssetsManager : IDisposable
{
    AssetsManager AssetsManager { get; }
    AssetsFileInstance ResourcesAssetsFileInstance { get; }
    Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; }
    Dictionary<AssetsFileInstance, Dictionary<string, List<long>>> CustomAssetBundlesContainers { get; }

    Dictionary<string, List<long>> AddCustomAssetBundleContainer(
        AssetsFileInstance fileInstance,
        AssetFileInfo assetBundleFile);

    EditableAnimatorController ReadControllerFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId);

    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance assetsFileInstance,
        AssetPPtr clipPPtr);
}