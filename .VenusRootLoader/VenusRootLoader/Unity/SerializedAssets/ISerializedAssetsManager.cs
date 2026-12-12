using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Unity.SerializedAssets;

internal interface ISerializedAssetsManager : IDisposable
{
    AssetsManager AssetsManager { get; }
    Crc32Cache Crc32Cache { get; }
    AssetsFileInstance ResourcesAssetsFileInstance { get; }
    Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; }

    AssetsFileInstance GetAssetsFileInstanceFromBundlePath(string bundlePath);

    List<long> GetPathIdsFromNamedAssetInCab(
        AssetsFileInstance fileInstance,
        string assetPathInBundle);

    AnimIdController ReadAnimIdControllerFromSerialized(
        AssetsFileInstance fileInstance,
        long controllerPathId);

    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance fileInstance,
        AssetPPtr clipPPtr);
}