using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Unity.AssetReference;

internal sealed class SpriteAssetReferenceFromResources : ISpriteAssetReference
{
    internal string ResourcesPath { get; }
    internal int? ArrayIndex { get; }

    internal SpriteAssetReferenceFromResources(string resourcesPath)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = null;
    }

    internal SpriteAssetReferenceFromResources(string resourcesPath, int arrayIndex)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = arrayIndex;
    }
}