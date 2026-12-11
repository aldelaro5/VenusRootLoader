using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

public sealed class KeyFrameFloat : KeyFrame
{
    public float InSlope { get; set; }
    public float OutSlope { get; set; }
    public float Value { get; set; }

    public KeyFrameFloat(
        float inSlope,
        float outSlope,
        float value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedCurveKey(
        int baseBindingIndex,
        List<SerializedAssetsManager.StreamedCurveKey> streamedCurveKeys)
    {
        streamedCurveKeys.Add(
            new()
            {
                BindingIndex = (uint)baseBindingIndex,
                InSlope = InSlope,
                OutSlope = OutSlope,
                Value = Value
            });
    }
}