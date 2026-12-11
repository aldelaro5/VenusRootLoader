using VenusRootLoader.Api.Unity.AssetReference;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

public sealed class KeyFrameWithValueCollection : KeyFrameWithValueCollection<KeyFrameSprite>
{
    public void Add(int frameNumber, SpriteAssetReference value) => KeyFramesWithValues.Add(frameNumber, new(value));

    public void SetAllValues(SpriteAssetReference value)
    {
        foreach (KeyFrameSprite keyFrame in KeyFramesWithValues.Values)
            keyFrame.Value = value;
    }
}