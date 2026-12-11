using UnityEngine;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;

public sealed class KeyFrameWithVector3ValueCollection : KeyFrameWithValueCollection<KeyFrameVector3>
{
    public void Add(int key, Vector3 value) => Keyframes.Add(key, new(Vector3.zero, Vector3.zero, value));

    public void Add(int key, Vector3 inSlope, Vector3 outSlope, Vector3 value) =>
        Keyframes.Add(key, new(inSlope, outSlope, value));

    public void SetAllValues(Vector3 value)
    {
        foreach (KeyFrameVector3 keyFrame in Keyframes.Values)
            keyFrame.Value = value;
    }
}