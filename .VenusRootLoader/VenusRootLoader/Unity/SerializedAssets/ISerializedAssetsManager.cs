using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Unity.SerializedAssets;

/// <summary>
/// A service that handles Unity serialized assets. Its main functions are deserialization, serialization and tracking of
/// resources paths. It is meant to stay in memory from the collection until the service is disposed when the game is
/// ready to be booted. The service implicates the creation of a generated asset bundle that will be used to store
/// modified assets and its creation will happen when the service is disposed.
/// </summary>
internal interface ISerializedAssetsManager : IDisposable
{
    /// <summary>
    /// The assets manager.
    /// </summary>
    AssetsManager AssetsManager { get; }

    /// <summary>
    /// The CRC32 cache used for AnimationClips deserialization.
    /// </summary>
    Crc32Cache Crc32Cache { get; }

    /// <summary>
    /// The resources.assets file instance that's present in the data.unity3d asset bundle.
    /// </summary>
    AssetsFileInstance ResourcesAssetsFileInstance { get; }

    /// <summary>
    /// A mapping from resources paths to their list of matching path ids. The first element is always considered the main
    /// asset and any elements after corresponds to their matching ordered assets array elements if applicable.
    /// </summary>
    Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; }

    /// <summary>
    /// The resources path segments of all resources residing under <c>Prefabs/Objects</c>.
    /// </summary>
    HashSet<string> ObjectPrefabsResourcesPaths { get; }

    /// <summary>
    /// Obtains the assets first file instance from an asset bundle file path. If the file instance was already loaded, it will be returned.
    /// </summary>
    /// <param name="bundlePath">The asset bundle path to load the file instance from.</param>
    /// <returns>The first assets file instance from the asset bundle file located at <see cref="bundlePath"/></returns>
    AssetsFileInstance GetAssetsFileInstanceFromBundlePath(string bundlePath);

    /// <summary>
    /// Obtains the list of path ids that matches an asset path for a custom asset bundle.
    /// </summary>
    /// <param name="fileInstance">The assets file instance.</param>
    /// <param name="assetPathInBundle">The asset path.</param>
    /// <returns>The list of path ids corresponding to the found asset in the custom asset bundle file.</returns>
    List<long> GetPathIdsFromNamedAssetInCab(
        AssetsFileInstance fileInstance,
        string assetPathInBundle);

    /// <summary>
    /// Deserialize an <see cref="AnimIdController"/> from a serialized AnimatorController.
    /// </summary>
    /// <param name="fileInstance">The file instance holding the AnimatorController</param>
    /// <param name="controllerPathId">The path id inside <see cref="fileInstance"/> leading to the AnimatorController</param>
    /// <returns>A <see cref="AnimIdController"/> that be used with <see cref="AnimIdLeaf"/></returns>
    AnimIdController ReadAnimIdControllerFromSerialized(
        AssetsFileInstance fileInstance,
        long controllerPathId);

    /// <summary>
    /// Deserialize an <see cref="EditableAnimationClip"/> from a serialized AnimationClip.
    /// </summary>
    /// <param name="fileInstance">The file instance holding the AnimationClip</param>
    /// <param name="clipPathId">The path id inside <see cref="fileInstance"/> leading to the AnimationClip</param>
    /// <returns>A <see cref="EditableAnimationClip"/>.</returns>
    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance fileInstance,
        long clipPathId);
}