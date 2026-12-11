using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

public closed class KeyFrameWithValueCollection<T> : IDictionary<int, T>, IKeyFrameCollection
    where T : KeyFrame
{
    protected SortedList<int, T> Keyframes { get; } = [];

    ICollection<int> IDictionary<int, T>.Keys => Keyframes.Keys;
    ICollection<T> IDictionary<int, T>.Values => Keyframes.Values;

    public IList<int> FrameNumbers => Keyframes.Keys;
    public IList<T> Values => Keyframes.Values;

    public T this[int key]
    {
        get => Keyframes[key];
        set => Keyframes[key] = value;
    }

    public IEnumerator<KeyValuePair<int, T>> GetEnumerator() => Keyframes.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Add(KeyValuePair<int, T> item) => Keyframes.Add(item.Key, item.Value);
    public void Clear() => Keyframes.Clear();
    public bool Contains(KeyValuePair<int, T> item) => Keyframes.Contains(item);

    public void CopyTo(KeyValuePair<int, T>[] array, int arrayIndex)
    {
        int index = arrayIndex;
        foreach (KeyValuePair<int, T> keyframe in Keyframes)
        {
            array[index] = keyframe;
            index++;
        }
    }

    public int Count => Keyframes.Count;
    public bool IsReadOnly => false;
    public bool ContainsKey(int key) => Keyframes.ContainsKey(key);

    public bool TryGetValue(int key, [UnscopedRef] out T value) =>
        Keyframes.TryGetValue(key, out value);

    public void Add(int key, T value) => Keyframes.Add(key, value);
    public bool Remove(KeyValuePair<int, T> item) => Keyframes.Remove(item.Key);
    public bool Remove(int key) => Keyframes.Remove(key);

    public void MoveKeyFrame(int existingFrame, int newFrame)
    {
        T keyframe = Keyframes[existingFrame];
        Keyframes.Remove(existingFrame);
        Keyframes.Add(newFrame, keyframe);
    }

    public void ScaleKeyFramesToDuration(int newFrameCount)
    {
        float existingFrameCount = Keyframes.Keys[^1];
        List<KeyValuePair<int, T>> keyFrames = Keyframes.ToList();
        Keyframes.Clear();
        foreach (KeyValuePair<int, T> keyFrame in keyFrames)
        {
            float keyFramePositionRatio = keyFrame.Key / existingFrameCount;
            int newFrameNumber = (int)Math.Round(keyFramePositionRatio * newFrameCount, MidpointRounding.AwayFromZero);
            if (Keyframes.Count > 0)
            {
                int lastFrameNumber = Keyframes.Keys[^1];
                newFrameNumber = Math.Max(lastFrameNumber + 1, newFrameNumber);
            }

            Keyframes.Add(newFrameNumber, keyFrame.Value);
        }
    }
}