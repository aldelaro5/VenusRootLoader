using CommunityToolkit.Diagnostics;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public enum AnimstateVariant
{
    None,
    Flying,
    FlyingInIce,
    Talking,
    TalkingInIce,
    FlyingWhileTalking,
    FlyingWhileTalkingInIce,
    Back,
    BackInIce,
    InIce
}

public sealed class AnimatorStateCollection : IDictionary<string, AnimatorState>
{
    private Dictionary<string, AnimatorState> States { get; } = [];

    private static readonly string[] StandardAnimationsNames = Enum.GetNames(typeof(MainManager.Animations));
    private static readonly int StandardAnimationsCount = StandardAnimationsNames.Length;

    private static readonly HashSet<string> InvalidAnimstateNames =
        Enumerable.Range(StandardAnimationsCount, 99 - StandardAnimationsCount + 1)
            .Select(x => x.ToString())
            .ToHashSet();

    private static readonly Dictionary<AnimstateVariant, string> VariantToSuffix = new()
    {
        [AnimstateVariant.Flying] = "f",
        [AnimstateVariant.FlyingInIce] = "fi",
        [AnimstateVariant.Talking] = "t",
        [AnimstateVariant.TalkingInIce] = "ti",
        [AnimstateVariant.FlyingWhileTalking] = "ft",
        [AnimstateVariant.FlyingWhileTalkingInIce] = "fti",
        [AnimstateVariant.Back] = "b",
        [AnimstateVariant.BackInIce] = "bi",
        [AnimstateVariant.InIce] = "i"
    };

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
        set => SetOrAddWithIntKey(key, value, AnimstateVariant.None, false);
    }

    public AnimatorState this[int key, AnimstateVariant variant]
    {
        get
        {
            string keyName = AppendVariantString(key.ToString(), variant);
            return States[keyName];
        }
        set => SetOrAddWithIntKey(key, value, variant, false);
    }

    public AnimatorState this[MainManager.Animations key]
    {
        get => States[StandardAnimationsNames[(int)key]];
        set => SetOrAddWithAnimationsKey(key, value, AnimstateVariant.None, false);
    }

    public AnimatorState this[MainManager.Animations key, AnimstateVariant variant]
    {
        get
        {
            string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
            return States[keyName];
        }
        set => SetOrAddWithAnimationsKey(key, value, variant, false);
    }

    public IEnumerator<KeyValuePair<string, AnimatorState>> GetEnumerator() => States.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(KeyValuePair<string, AnimatorState> item) => States.Contains(item);

    public bool ContainsKey(string key) => States.ContainsKey(key);

    public bool ContainsKey(int key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return States.ContainsKey(keyName);
    }

    public bool ContainsKeyNoVariant(int key) => States.ContainsKey(key.ToString());

    public bool ContainsKeyAnyVariant(int key)
    {
        string keyName = key.ToString();
        return States.ContainsKey(keyName) ||
               VariantToSuffix.Values.Any(suffix => States.ContainsKey(keyName + suffix));
    }

    public bool ContainsKey(MainManager.Animations key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return States.ContainsKey(keyName);
    }

    public bool ContainsKeyNoVariant(MainManager.Animations key) =>
        States.ContainsKey(StandardAnimationsNames[(int)key]);

    public bool ContainsKeyAnyVariant(MainManager.Animations key)
    {
        string keyName = StandardAnimationsNames[(int)key];
        return States.ContainsKey(keyName) ||
               VariantToSuffix.Values.Any(suffix => States.ContainsKey(keyName + suffix));
    }

    public bool TryGetValue(string key, [UnscopedRef] out AnimatorState value) => States.TryGetValue(key, out value);

    public bool TryGetValue(int key, [UnscopedRef] out AnimatorState value) =>
        States.TryGetValue(key.ToString(), out value);

    public bool TryGetValue(int key, AnimstateVariant variant, [UnscopedRef] out AnimatorState value)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return States.TryGetValue(keyName, out value);
    }

    public bool TryGetValue(MainManager.Animations key, [UnscopedRef] out AnimatorState value) =>
        States.TryGetValue(StandardAnimationsNames[(int)key], out value);

    public bool TryGetValue(MainManager.Animations key, AnimstateVariant variant, [UnscopedRef] out AnimatorState value)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return States.TryGetValue(keyName, out value);
    }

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
    public void Add(int key, AnimatorState value) => SetOrAddWithIntKey(key, value, AnimstateVariant.None, true);

    public void Add(int key, AnimstateVariant variant, AnimatorState value) =>
        SetOrAddWithIntKey(key, value, variant, true);

    public void Add(MainManager.Animations key, AnimatorState value) =>
        SetOrAddWithAnimationsKey(key, value, AnimstateVariant.None, true);

    public void Add(MainManager.Animations key, AnimstateVariant variant, AnimatorState value) =>
        SetOrAddWithAnimationsKey(key, value, variant, true);

    public bool Remove(KeyValuePair<string, AnimatorState> item) => States.Remove(item.Key);
    public bool Remove(string key) => States.Remove(key);
    public bool Remove(int key) => States.Remove(key.ToString());

    public bool Remove(int key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return States.Remove(keyName);
    }

    public bool Remove(MainManager.Animations key) => States.Remove(StandardAnimationsNames[(int)key]);

    public bool Remove(MainManager.Animations key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return States.Remove(keyName);
    }

    public void Clear() => States.Clear();

    private void SetOrAddWithStringKey(string key, AnimatorState value, bool add)
    {
        if (add)
            States.Add(key, value);
        else
            States[key] = value;
    }

    private void SetOrAddWithIntKey(int key, AnimatorState value, AnimstateVariant variant, bool add)
    {
        if (key < StandardAnimationsCount)
        {
            SetOrAddWithAnimationsKey((MainManager.Animations)key, value, variant, add);
        }
        else
        {
            string keyName = key.ToString();
            EnsureValidAnimstateName(keyName);
            keyName = AppendVariantString(keyName, variant);
            if (add)
                States.Add(keyName, value);
            else
                States[keyName] = value;
        }
    }

    private void SetOrAddWithAnimationsKey(
        MainManager.Animations key,
        AnimatorState value,
        AnimstateVariant variant,
        bool add)
    {
        string keyName = StandardAnimationsNames[(int)key];
        keyName = AppendVariantString(keyName, variant);
        if (add)
            States.Add(keyName, value);
        else
            States[keyName] = value;
    }

    private static string AppendVariantString(string keyName, AnimstateVariant variant)
    {
        return variant != AnimstateVariant.None
            ? keyName + VariantToSuffix[variant]
            : keyName;
    }
}