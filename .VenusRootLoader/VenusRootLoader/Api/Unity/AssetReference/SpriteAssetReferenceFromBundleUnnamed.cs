using AssetsTools.NET.Extra;

namespace VenusRootLoader.Api.Unity.AssetReference;

public sealed class SpriteAssetReferenceFromBundleUnnamed : SpriteAssetReference
{
    public string BundlePath => FileInstance.parentBundle.path;
    internal AssetsFileInstance FileInstance { get; }
    internal long PathId { get; }

    internal SpriteAssetReferenceFromBundleUnnamed(AssetsFileInstance fileInstance, long pathId)
    {
        PathId = pathId;
        FileInstance = fileInstance;
    }
}