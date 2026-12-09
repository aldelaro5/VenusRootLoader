using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Unity.AssetReference;

internal sealed class SpriteAssetReferenceFromBundleUnnamed : ISpriteAssetReference
{
    internal AssetsFileInstance FileInstance { get; }
    internal long PathId { get; }

    internal SpriteAssetReferenceFromBundleUnnamed(AssetsFileInstance fileInstance, long pathId)
    {
        PathId = pathId;
        FileInstance = fileInstance;
    }
}