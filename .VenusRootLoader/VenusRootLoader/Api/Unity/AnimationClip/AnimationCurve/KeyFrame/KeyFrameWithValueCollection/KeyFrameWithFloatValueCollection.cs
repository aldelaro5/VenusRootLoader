namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

public sealed class KeyFrameWithFloatValueCollection : KeyFrameWithValueCollection<KeyFrameFloat>
{
    public void Add(int key, float value) => Keyframes.Add(key, new(0, 0, value));

    public void Add(int key, float inSlope, float outSlope, float value) =>
        Keyframes.Add(key, new(inSlope, outSlope, value));

    public void SetAllValues(float value)
    {
        foreach (KeyFrameFloat keyFrame in Keyframes.Values)
            keyFrame.Value = value;
    }
}