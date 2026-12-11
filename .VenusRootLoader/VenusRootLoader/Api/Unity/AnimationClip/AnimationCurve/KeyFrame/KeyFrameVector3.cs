using UnityEngine;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

public sealed class KeyFrameVector3 : KeyFrame
{
    public Vector3 InSlope { get; set; }
    public Vector3 OutSlope { get; set; }
    public Vector3 Value { get; set; }

    public KeyFrameVector3(
        Vector3 inSlope,
        Vector3 outSlope,
        Vector3 value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedCurveKey(
        int baseBindingIndex,
        List<SerializedAssetsManager.StreamedCurveKey> streamedCurveKeys)
    {
        for (int j = 0; j < 3; j++)
        {
            streamedCurveKeys.Add(
                new()
                {
                    BindingIndex = (uint)(baseBindingIndex + j),
                    InSlope = InSlope[j],
                    OutSlope = OutSlope[j],
                    Value = Value[j]
                });
        }
    }
}