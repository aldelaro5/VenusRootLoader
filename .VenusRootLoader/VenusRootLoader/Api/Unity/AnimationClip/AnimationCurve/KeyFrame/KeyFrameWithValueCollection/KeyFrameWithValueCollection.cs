using VenusRootLoader.Api.Unity.AssetReference;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

public sealed class KeyFrameWithValueCollection : KeyFrameWithValueCollection<KeyFrameSprite>
{
    public void Add(int key, SpriteAssetReference value) => Keyframes.Add(key, new(value));

    public void SetAllValues(SpriteAssetReference value)
    {
        foreach (KeyFrameSprite keyFrame in Keyframes.Values)
            keyFrame.Value = value;
    }
}