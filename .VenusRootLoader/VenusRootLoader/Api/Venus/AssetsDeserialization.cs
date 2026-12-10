using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

// ReSharper disable CheckNamespace
// ReSharper disable UnusedMember.Global

namespace VenusRootLoader.Api;

public partial class Venus
{
    public EditableAnimatorController MakeAnimatorControllerFromAssetBundleEditable(
        string assetBundleFullPath,
        string assetPathInBundle)
    {
        AssetsFileInstance fileInstance =
            SerializedAssetsManager.GetAssetsFileInstanceFromBundlePath(assetBundleFullPath);

        string assetPath = assetPathInBundle;
        if (!assetPath.EndsWith(".controller"))
            assetPath += ".controller";

        List<long> pathIds = SerializedAssetsManager.GetPathIdsFromNamedAssetInCab(fileInstance, assetPath);
        return SerializedAssetsManager.ReadControllerFromSerialized(fileInstance, pathIds[0]);
    }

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
        return SerializedAssetsManager.ReadClipFromSerialized(fileInstance, new(0, pathIds[0]));
    }
}