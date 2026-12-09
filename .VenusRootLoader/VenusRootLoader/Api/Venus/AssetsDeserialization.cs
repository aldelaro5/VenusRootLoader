using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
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
        AssetsManager assetsManager = SerializedAssetsManager.AssetsManager;
        BundleFileInstance bundleFileInstance = assetsManager.LoadBundleFile(assetBundleFullPath);
        AssetsFileInstance fileInstance = assetsManager.LoadAssetsFileFromBundle(bundleFileInstance, 0);
        if (!SerializedAssetsManager.CustomAssetBundlesContainers.TryGetValue(
                fileInstance,
                out Dictionary<string, List<long>> containerMapping))
        {
            AssetFileInfo assetBundleFile = fileInstance.file.GetAssetInfo(1);
            if (assetBundleFile.TypeId != (int)AssetClassID.AssetBundle)
            {
                ThrowHelper.ThrowFormatException(
                    "The asset bundle is invalid because it does not contain an AssetBundle asset at path id 1.");
            }

            containerMapping = SerializedAssetsManager.AddCustomAssetBundleContainer(fileInstance, assetBundleFile);
        }

        if (!containerMapping.TryGetValue(assetPathInBundle, out List<long> pathIds))
        {
            ThrowHelper.ThrowArgumentException(
                nameof(assetPathInBundle),
                $"No such asset exists in this bundle at {assetPathInBundle}");
        }

        AssetFileInfo assetFile = fileInstance.file.GetAssetInfo(pathIds[0]);
        if (assetFile.TypeId != (int)AssetClassID.AnimatorController)
        {
            ThrowHelper.ThrowArgumentException(
                nameof(assetPathInBundle),
                $"The asset in this bundle at {assetPathInBundle} is not an animator controller.");
        }

        return SerializedAssetsManager.ReadControllerFromSerialized(fileInstance, pathIds[0]);
    }
}