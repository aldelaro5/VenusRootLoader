using AssetsTools.NET;
using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Unity.AssetReference;

internal sealed class SpriteAssetReferenceFromBundleUnnamed : ISpriteAssetReference
{
    internal AssetPPtr PPtr { get; }

    internal SpriteAssetReferenceFromBundleUnnamed(AssetPPtr pPtr)
    {
        PPtr = pPtr;
    }
}