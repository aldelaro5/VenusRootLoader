namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

public sealed class KeyFrameWithFloatValueCollection : KeyFrameWithValueCollection<KeyFrameFloat>
{
    public void Add(int frameNumber, float value) => KeyFramesWithValues.Add(frameNumber, new(0, 0, value));

    public void Add(int frameNumber, float inSlope, float outSlope, float value) =>
        KeyFramesWithValues.Add(frameNumber, new(inSlope, outSlope, value));

    public void SetAllValues(float value)
    {
        foreach (KeyFrameFloat keyFrame in KeyFramesWithValues.Values)
            keyFrame.Value = value;
    }
}