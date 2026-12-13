namespace VenusRootLoader.Api.Unity.AssetReference;

/// <summary>
/// A reference to a sprite that resides in the base game's resources.
/// </summary>
public sealed class SpriteAssetReferenceFromResources : SpriteAssetReference
{
    /// <summary>
    /// The resources path leading to the sprite.
    /// </summary>
    public string ResourcesPath { get; set; }

    /// <summary>
    /// The array index of the sprite. If this is null, it means this is a standalone sprite that isn't part of an array.
    /// </summary>
    public int? ArrayIndex { get; set; }

    /// <summary>
    /// Creates a reference to a standalone sprite residing in the base game resources and that isn't
    /// part of a sprite array.
    /// </summary>
    /// <param name="resourcesPath">The resources path of the sprite.</param>
    public SpriteAssetReferenceFromResources(string resourcesPath)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = null;
    }

    /// <summary>
    /// Creates a reference to a sprite residing in the base game resources and that is part of a sprite array.
    /// </summary>
    /// <param name="resourcesPath">The resources path of the sprite.</param>
    /// <param name="arrayIndex">The array index of the sprite.</param>
    public SpriteAssetReferenceFromResources(string resourcesPath, int arrayIndex)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = arrayIndex;
    }
}