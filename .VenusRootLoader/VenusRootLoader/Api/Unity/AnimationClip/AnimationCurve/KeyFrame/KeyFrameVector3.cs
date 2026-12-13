using UnityEngine;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

/// <summary>
/// A key frame containing a <see cref="Vector3"/> value whose slope values are <see cref="Vector3"/>s.
/// </summary>
public sealed class KeyFrameVector3 : KeyFrame
{
    /// <summary>
    /// The tangent slope when going into this key frame for each component of the vector.
    /// </summary>
    public Vector3 InSlope { get; set; }

    /// <summary>
    /// The tangent slope when going out of this key frame for each component of the vector.
    /// </summary>
    public Vector3 OutSlope { get; set; }

    /// <summary>
    /// The value associated with this key frame for each component of the vector.
    /// </summary>
    public Vector3 Value { get; set; }

    /// <summary>
    /// Creates a new <see cref="Vector3"/> key frame.
    /// </summary>
    /// <param name="inSlope">The tangent slope when going into this key frame for each component of the vector.</param>
    /// <param name="outSlope">The tangent slope when going out of this key frame for each component of the vector.</param>
    /// <param name="value">The value associated with this key frame for each component of the vector.</param>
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