using UnityEngine;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

/// <summary>
/// A <see cref="KeyFrameWithValueCollection{T}"/> that stores <see cref="KeyFrameVector3"/>.
/// </summary>
public sealed class KeyFrameWithVector3ValueCollection : KeyFrameWithValueCollection<KeyFrameVector3>
{
    /// <summary>
    /// Adds a key frame with the provided frame number and value to this collection where both slop values are set to <see cref="Vector3.zero"/>.
    /// </summary>
    /// <param name="frameNumber">The frame number assuming 60 fps.</param>
    /// <param name="value">The value of the key frame to add.</param>
    /// <exception cref="T:System.ArgumentException">A key frame with the same number already exists in this collection.</exception>
    public void Add(int frameNumber, Vector3 value) =>
        KeyFramesWithValues.Add(frameNumber, new(Vector3.zero, Vector3.zero, value));

    /// <summary>
    /// Adds a key frame with the provided frame number, value and slope values to this collection.
    /// </summary>
    /// <param name="frameNumber">The frame number assuming 60 fps.</param>
    /// <param name="inSlope">The <see cref="KeyFrameFloat.InSlope"/> value of the key frame.</param>
    /// <param name="outSlope">The <see cref="KeyFrameFloat.OutSlope"/> value of the key frame</param>
    /// <param name="value">The value of the key frame.</param>
    /// <exception cref="T:System.ArgumentException">A key frame with the same number already exists in this collection.</exception>
    public void Add(int frameNumber, Vector3 inSlope, Vector3 outSlope, Vector3 value) =>
        KeyFramesWithValues.Add(frameNumber, new(inSlope, outSlope, value));

    /// <summary>
    /// Sets all key frame values with a specified value.
    /// </summary>
    /// <param name="value">The value to set all key frame values.</param>
    public void SetAllValues(Vector3 value)
    {
        foreach (KeyFrameVector3 keyFrame in KeyFramesWithValues.Values)
            keyFrame.Value = value;
    }
}