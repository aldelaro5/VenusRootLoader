namespace VenusRootLoader.Api.Unity.AssetReference;

public sealed class SpriteAssetReferenceFromResources : SpriteAssetReference
{
    public string ResourcesPath { get; set; }
    public int? ArrayIndex { get; set; }

    public SpriteAssetReferenceFromResources(string resourcesPath)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = null;
    }

    public SpriteAssetReferenceFromResources(string resourcesPath, int arrayIndex)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = arrayIndex;
    }
}