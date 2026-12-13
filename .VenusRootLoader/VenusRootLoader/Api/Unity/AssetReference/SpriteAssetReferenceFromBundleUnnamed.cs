using AssetsTools.NET.Extra;

namespace VenusRootLoader.Api.Unity.AssetReference;

/// <summary>
/// A reference to a sprite that resides in a custom asset bundle, but doesn't have a name meaning it cannot be reached by an
/// asset path. You cannot create this type of sprite reference, and it is only provided by VenusRootLoader when deserializing
/// assets which references a sprite directly without a name. Since there's no way to address the sprite directly, this
/// reference type is immutable and is only there to indicate the reference.
/// </summary>
public sealed class SpriteAssetReferenceFromBundleUnnamed : SpriteAssetReference
{
    /// <summary>
    /// Path of the bundle file where this sprite resides.
    /// </summary>
    public string BundlePath => FileInstance.parentBundle.path;

    internal AssetsFileInstance FileInstance { get; }
    internal long PathId { get; }

    internal SpriteAssetReferenceFromBundleUnnamed(AssetsFileInstance fileInstance, long pathId)
    {
        PathId = pathId;
        FileInstance = fileInstance;
    }
}