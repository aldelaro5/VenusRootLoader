using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

/// <summary>
/// A key frame collection that includes their values. It behaves like a specialized <see cref="SortedList"/> where the key
/// is a frame number assuming 60 frames per second.
/// </summary>
/// <typeparam name="T">The type of key frame this collection stores.</typeparam>
public closed class KeyFrameWithValueCollection<T> : IDictionary<int, T>, IKeyFrameCollection
    where T : KeyFrame
{
    protected SortedList<int, T> KeyFramesWithValues { get; } = [];

    ICollection<int> IDictionary<int, T>.Keys => KeyFramesWithValues.Keys;
    ICollection<T> IDictionary<int, T>.Values => KeyFramesWithValues.Values;

    public IList<int> FrameNumbers => KeyFramesWithValues.Keys;

    /// <summary>
    /// The ordered list of key frames in this collection.
    /// </summary>
    public IList<T> Values => KeyFramesWithValues.Values;

    public T this[int key]
    {
        get => KeyFramesWithValues[key];
        set => KeyFramesWithValues[key] = value;
    }

    public IEnumerator<KeyValuePair<int, T>> GetEnumerator() => KeyFramesWithValues.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Add(KeyValuePair<int, T> item) => KeyFramesWithValues.Add(item.Key, item.Value);
    public void Clear() => KeyFramesWithValues.Clear();
    public bool Contains(KeyValuePair<int, T> item) => KeyFramesWithValues.Contains(item);

    public void CopyTo(KeyValuePair<int, T>[] array, int arrayIndex)
    {
        int index = arrayIndex;
        foreach (KeyValuePair<int, T> keyframe in KeyFramesWithValues)
        {
            array[index] = keyframe;
            index++;
        }
    }

    public int Count => KeyFramesWithValues.Count;
    public bool IsReadOnly => false;
    public bool ContainsKey(int key) => KeyFramesWithValues.ContainsKey(key);

    public bool TryGetValue(int key, [UnscopedRef] out T value) =>
        KeyFramesWithValues.TryGetValue(key, out value);

    public void Add(int key, T value) => KeyFramesWithValues.Add(key, value);
    public bool Remove(KeyValuePair<int, T> item) => KeyFramesWithValues.Remove(item.Key);
    public bool Remove(int key) => KeyFramesWithValues.Remove(key);

    public void MoveKeyFrame(int existingFrame, int newFrame)
    {
        T keyframe = KeyFramesWithValues[existingFrame];
        KeyFramesWithValues.Remove(existingFrame);
        KeyFramesWithValues.Add(newFrame, keyframe);
    }

    public void ScaleKeyFramesToDuration(int newFrameCount)
    {
        float existingFrameCount = KeyFramesWithValues.Keys[^1];
        List<KeyValuePair<int, T>> keyFrames = KeyFramesWithValues.ToList();
        KeyFramesWithValues.Clear();
        foreach (KeyValuePair<int, T> keyFrame in keyFrames)
        {
            float keyFramePositionRatio = keyFrame.Key / existingFrameCount;
            int newFrameNumber = (int)Math.Round(keyFramePositionRatio * newFrameCount, MidpointRounding.AwayFromZero);
            if (KeyFramesWithValues.Count > 0)
            {
                int lastFrameNumber = KeyFramesWithValues.Keys[^1];
                newFrameNumber = Math.Max(lastFrameNumber + 1, newFrameNumber);
            }

            KeyFramesWithValues.Add(newFrameNumber, keyFrame.Value);
        }
    }
}