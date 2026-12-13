using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

// ReSharper disable CheckNamespace
// ReSharper disable UnusedMember.Global

namespace VenusRootLoader.Api;

public partial class Venus
{
    /// <summary>
    /// Deserialize an AnimatorController residing in a Unity asset bundle into an <see cref="AnimIdController"/>.
    /// </summary>
    /// <param name="assetBundleFullPath">The path of the asset bundle file.</param>
    /// <param name="assetPathInBundle">The asset path leading to the AnimatorController inside the asset bundle. This path
    /// may or may not include the <c>.controller</c> extension.</param>
    /// <returns>The <see cref="AnimIdController"/> that can be used with <see cref="AnimIdLeaf"/>.</returns>
    public AnimIdController MakeAnimatorControllerFromAssetBundleEditable(
        string assetBundleFullPath,
        string assetPathInBundle)
    {
        AssetsFileInstance fileInstance =
            SerializedAssetsManager.GetAssetsFileInstanceFromBundlePath(assetBundleFullPath);

        string assetPath = assetPathInBundle;
        if (!assetPath.EndsWith(".controller"))
            assetPath += ".controller";

        List<long> pathIds = SerializedAssetsManager.GetPathIdsFromNamedAssetInCab(fileInstance, assetPath);
        SerializedAssetsManager.Crc32Cache.AddAssetsFileToCache(SerializedAssetsManager.AssetsManager, fileInstance);
        return SerializedAssetsManager.ReadAnimIdControllerFromSerialized(fileInstance, pathIds[0]);
    }

    /// <summary>
    /// Deserialize an AnimationClip residing in a Unity asset bundle into an <see cref="EditableAnimationClip"/>.
    /// </summary>
    /// <param name="assetBundleFullPath">The path of the asset bundle file.</param>
    /// <param name="assetPathInBundle">The asset path leading to the AnimationClip inside the asset bundle. This path
    /// may or may not include the <c>.anim</c> extension.</param>
    /// <returns>The <see cref="EditableAnimationClip"/>.</returns>
    public EditableAnimationClip MakeAnimationClipFromAssetBundleEditable(
        string assetBundleFullPath,
        string assetPathInBundle)
    {
        AssetsFileInstance fileInstance =
            SerializedAssetsManager.GetAssetsFileInstanceFromBundlePath(assetBundleFullPath);

        string assetPath = assetPathInBundle;
        if (!assetPath.EndsWith(".anim"))
            assetPath += ".anim";

        List<long> pathIds = SerializedAssetsManager.GetPathIdsFromNamedAssetInCab(fileInstance, assetPath);
        SerializedAssetsManager.Crc32Cache.AddAssetsFileToCache(SerializedAssetsManager.AssetsManager, fileInstance);
        return SerializedAssetsManager.ReadClipFromSerialized(fileInstance, pathIds[0]);
    }
}