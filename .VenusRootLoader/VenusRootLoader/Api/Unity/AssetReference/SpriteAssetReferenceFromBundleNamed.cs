namespace VenusRootLoader.Api.Unity.AssetReference;

public sealed class SpriteAssetReferenceFromBundleNamed : SpriteAssetReference
{
    public string AssetBundlePath { get; set; }
    public string AssetPathInBundle { get; set; }
    public int? ArrayIndex { get; set; }

    public SpriteAssetReferenceFromBundleNamed(string bundlePath, string assetPathInBundle)
    {
        AssetBundlePath = bundlePath;
        AssetPathInBundle = assetPathInBundle;
        ArrayIndex = null;
    }

    public SpriteAssetReferenceFromBundleNamed(string bundlePath, string assetPathInBundle, int arrayIndex)
    {
        AssetBundlePath = bundlePath;
        AssetPathInBundle = assetPathInBundle;
        ArrayIndex = arrayIndex;
    }
}