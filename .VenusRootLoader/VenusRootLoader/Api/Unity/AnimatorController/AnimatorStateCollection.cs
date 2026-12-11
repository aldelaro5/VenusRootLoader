using CommunityToolkit.Diagnostics;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class AnimatorStateCollection : IDictionary<string, AnimatorState>
{
    private Dictionary<string, AnimatorState> States { get; } = [];

    private static readonly string[] StandardAnimationsNames = Enum.GetNames(typeof(MainManager.Animations));
    private static readonly int StandardAnimationsCount = StandardAnimationsNames.Length;

    private static readonly HashSet<string> InvalidAnimstateNames =
        Enumerable.Range(StandardAnimationsCount, 99 - StandardAnimationsCount + 1)
            .Select(x => x.ToString())
            .ToHashSet();

    private static void EnsureValidAnimstateName(string animstateName)
    {
        if (InvalidAnimstateNames.Contains(animstateName))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(
                nameof(animstateName),
                $"The animstate {animstateName} is invalid because it is between {StandardAnimationsCount.ToString()} " +
                $"and 99 which are reserved by the game, but do not have defined semantics.");
        }
    }

    public int Count => States.Count;
    public bool IsReadOnly => false;
    public ICollection<string> Keys => States.Keys;
    public ICollection<AnimatorState> Values => States.Values;

    public AnimatorState this[string key]
    {
        get => States[key];
        set => SetOrAddWithStringKey(key, value, false);
    }

    public AnimatorState this[int key]
    {
        get => States[key.ToString()];
        set => SetOrAddWithIntKey(key, value, false);
    }

    public AnimatorState this[MainManager.Animations key]
    {
        get => States[StandardAnimationsNames[(int)key]];
        set => SetOrAddWithAnimationsKey(key, value, false);
    }

    public IEnumerator<KeyValuePair<string, AnimatorState>> GetEnumerator() => States.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(KeyValuePair<string, AnimatorState> item) => States.Contains(item);

    public bool ContainsKey(string key) => States.ContainsKey(key);
    public bool ContainsKey(int key) => States.ContainsKey(key.ToString());
    public bool ContainsKey(MainManager.Animations key) => States.ContainsKey(StandardAnimationsNames[(int)key]);

    public bool TryGetValue(string key, [UnscopedRef] out AnimatorState value) => States.TryGetValue(key, out value);

    public bool TryGetValue(int key, [UnscopedRef] out AnimatorState value) =>
        States.TryGetValue(key.ToString(), out value);

    public bool TryGetValue(MainManager.Animations key, [UnscopedRef] out AnimatorState value) =>
        States.TryGetValue(StandardAnimationsNames[(int)key], out value);

    public void CopyTo(KeyValuePair<string, AnimatorState>[] array, int arrayIndex)
    {
        int index = arrayIndex;
        foreach (KeyValuePair<string, AnimatorState> animatorState in States)
        {
            array[index] = animatorState;
            index++;
        }
    }

    public void Add(KeyValuePair<string, AnimatorState> item) => States.Add(item.Key, item.Value);

    public void Add(string key, AnimatorState value) => SetOrAddWithStringKey(key, value, true);
    public void Add(int key, AnimatorState value) => SetOrAddWithIntKey(key, value, true);
    public void Add(MainManager.Animations key, AnimatorState value) => SetOrAddWithAnimationsKey(key, value, true);

    public bool Remove(KeyValuePair<string, AnimatorState> item) => States.Remove(item.Key);
    public bool Remove(string key) => States.Remove(key);
    public bool Remove(int key) => States.Remove(key.ToString());
    public bool Remove(MainManager.Animations key) => States.Remove(StandardAnimationsNames[(int)key]);

    public void Clear() => States.Clear();

    private void SetOrAddWithStringKey(string key, AnimatorState value, bool add)
    {
        if (int.TryParse(key, out int keyInt))
        {
            SetOrAddWithIntKey(keyInt, value, add);
        }
        else
        {
            EnsureValidAnimstateName(key);
            if (add)
                States.Add(key, value);
            else
                States[key] = value;
        }
    }

    private void SetOrAddWithIntKey(int key, AnimatorState value, bool add)
    {
        if (key < StandardAnimationsCount)
        {
            SetOrAddWithAnimationsKey((MainManager.Animations)key, value, add);
        }
        else
        {
            string keyName = key.ToString();
            EnsureValidAnimstateName(keyName);
            if (add)
                States.Add(keyName, value);
            else
                States[keyName] = value;
        }
    }

    private void SetOrAddWithAnimationsKey(MainManager.Animations key, AnimatorState value, bool add)
    {
        string keyName = StandardAnimationsNames[(int)key];
        if (add)
            States.Add(keyName, value);
        else
            States[keyName] = value;
    }
}