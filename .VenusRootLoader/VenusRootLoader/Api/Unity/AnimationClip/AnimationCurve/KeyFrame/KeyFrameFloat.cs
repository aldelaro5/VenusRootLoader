using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

/// <summary>
/// A key frame containing a float value whose slope values are floats.
/// </summary>
public sealed class KeyFrameFloat : KeyFrame
{
    /// <summary>
    /// The tangent slope when going into this key frame.
    /// </summary>
    public float InSlope { get; set; }

    /// <summary>
    /// The tangent slope when going out of this key frame.
    /// </summary>
    public float OutSlope { get; set; }

    /// <summary>
    /// The value associated with this key frame.
    /// </summary>
    public float Value { get; set; }

    /// <summary>
    /// Creates a new float key frame.
    /// </summary>
    /// <param name="inSlope">The tangent slope when going into this key frame.</param>
    /// <param name="outSlope">The tangent slope when going out of this key frame.</param>
    /// <param name="value">The value associated with this key frame.</param>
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