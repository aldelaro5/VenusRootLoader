using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Unity.AssetReference;

internal sealed class SpriteAssetReferenceFromBundleNamed : ISpriteAssetReference
{
    private readonly string _assetBundlePath;
    private readonly string _assetPath;

    internal SpriteAssetReferenceFromBundleNamed(string bundlePath, string assetPath)
    {
        _assetBundlePath = bundlePath;
        _assetPath = assetPath;
    }
}