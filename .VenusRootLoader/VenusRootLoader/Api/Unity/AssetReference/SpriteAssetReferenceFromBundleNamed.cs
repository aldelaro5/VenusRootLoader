namespace VenusRootLoader.Api.Unity.AssetReference;

/// <summary>
/// A reference to a sprite that resides in a custom asset bundle with a name. This only covers sprites which are loadable via
/// an asset path inside the bundle.
/// </summary>
public sealed class SpriteAssetReferenceFromBundleNamed : SpriteAssetReference
{
    /// <summary>
    /// The path of the asset bundle file.
    /// </summary>
    public string AssetBundlePath { get; set; }

    /// <summary>
    /// The asset path of the sprite inside the asset bundle. This includes the extension such as <c>.png</c>.
    /// </summary>
    public string AssetPathInBundle { get; set; }

    /// <summary>
    /// The array index of the sprite. If this is null, it means this is a standalone sprite that isn't part of an array.
    /// </summary>
    public int? ArrayIndex { get; set; }

    /// <summary>
    /// Creates a reference to a standalone sprite residing in an asset bundle reachable via an asset path and that isn't
    /// part of a sprite array.
    /// </summary>
    /// <param name="bundlePath">The path of the asset bundle file.</param>
    /// <param name="assetPathInBundle">The asset path of the sprite inside the asset bundle. This must include the file
    /// extension such as <c>.png</c></param>
    public SpriteAssetReferenceFromBundleNamed(string bundlePath, string assetPathInBundle)
    {
        AssetBundlePath = bundlePath;
        AssetPathInBundle = assetPathInBundle;
        ArrayIndex = null;
    }

    /// <summary>
    /// Creates a reference to a sprite residing in an asset bundle reachable via an asset path and that is part of a
    /// sprite array.
    /// </summary>
    /// <param name="bundlePath">The path of the asset bundle file.</param>
    /// <param name="assetPathInBundle">The asset path of the sprite inside the asset bundle. This must include the file
    /// extension such as <c>.png</c></param>
    /// <param name="arrayIndex">The array index of the sprite in its array.</param>
    public SpriteAssetReferenceFromBundleNamed(string bundlePath, string assetPathInBundle, int arrayIndex)
    {
        AssetBundlePath = bundlePath;
        AssetPathInBundle = assetPathInBundle;
        ArrayIndex = arrayIndex;
    }
}