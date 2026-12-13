using VenusRootLoader.Api.Unity.AssetReference;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

/// <summary>
/// A <see cref="KeyFrameWithValueCollection{T}"/> that stores <see cref="KeyFrameSprite"/>.
/// </summary>
public sealed class KeyFrameWithSpriteValueCollection : KeyFrameWithValueCollection<KeyFrameSprite>
{
    /// <summary>
    /// Adds a key frame with the provided frame number and value to this collection.
    /// </summary>
    /// <param name="frameNumber">The frame number assuming 60 fps.</param>
    /// <param name="value">The value of the key frame to add.</param>
    /// <exception cref="T:System.ArgumentException">A key frame with the same number already exists in this collection.</exception>
    public void Add(int frameNumber, SpriteAssetReference value) => KeyFramesWithValues.Add(frameNumber, new(value));

    /// <summary>
    /// Sets all key frame values with a specified value.
    /// </summary>
    /// <param name="value">The value to set all key frame values.</param>
    public void SetAllValues(SpriteAssetReference value)
    {
        foreach (KeyFrameSprite keyFrame in KeyFramesWithValues.Values)
            keyFrame.Value = value;
    }
}