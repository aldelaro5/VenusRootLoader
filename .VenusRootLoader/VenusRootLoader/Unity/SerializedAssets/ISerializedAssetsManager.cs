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

    AssetsFileInstance GetAssetsFileInstanceFromBundlePath(string bundlePath);

    List<long> GetPathIdsFromNamedAssetInCab(
        AssetsFileInstance fileInstance,
        string assetPathInBundle);

    EditableAnimatorController ReadControllerFromSerialized(
        AssetsFileInstance fileInstance,
        long controllerPathId);

    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance fileInstance,
        AssetPPtr clipPPtr);
}