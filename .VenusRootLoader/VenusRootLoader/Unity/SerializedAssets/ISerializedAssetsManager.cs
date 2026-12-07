using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Unity.SerializedAssets;

internal interface ISerializedAssetsManager : IDisposable
{
    AssetsManager AssetsManager { get; }
    AssetsFileInstance ResourcesAssetsFileInstance { get; }
    Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; }

    EditableAnimatorController ReadControllerFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId);

    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long clipPathId);
}