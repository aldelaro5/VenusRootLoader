using CommunityToolkit.Diagnostics;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace VenusRootLoader.Api.Unity.AnimatorController;

/// <summary>
/// A variant of an animstate. Except for <see cref="InIce"/>, these only applies to standard <see cref="MainManager.Animations"/>
/// in the base game as any custom playable one won't have them be used. Each variant (except for <see cref="None"/>) adds
/// a suffix to the underlying state name which allows it to exist alongside other variants. The game decides when to play
/// a particular variant depending on what the variant represents.
/// </summary>
public enum AnimstateVariant
{
    /// <summary>
    /// No variant and no suffix are added to the state name. The game plays this variant when no variant applies.
    /// </summary>
    None,

    /// <summary>
    /// Played when the entity is flying in the air. An <c>f</c> suffix is added to the underlying state name.
    /// </summary>
    Flying,

    /// <summary>
    /// Played when the entity is flying in the air while in ice. An <c>fi</c> suffix is added to the underlying state name.
    /// </summary>
    FlyingInIce,

    /// <summary>
    /// Played when the entity is talking. A <c>t</c> suffix is added to the underlying state name.
    /// </summary>
    Talking,

    /// <summary>
    /// Played when the entity is talking while in ice. A <c>ti</c> suffix is added to the underlying state name.
    /// </summary>
    TalkingInIce,

    /// <summary>
    /// Played when the entity is flying in the air while talking. An <c>ft</c> suffix is added to the underlying state name.
    /// </summary>
    FlyingWhileTalking,

    /// <summary>
    /// Played when the entity is flying in the air while talking and in ice. An <c>fti</c> suffix is added to the underlying state name.
    /// </summary>
    FlyingWhileTalkingInIce,

    /// <summary>
    /// Played when the entity supports back animations and is facing away from the screen while in a state of
    /// <see cref="MainManager.Animations.Idle"/>, <see cref="MainManager.Animations.Walk"/>, <see cref="MainManager.Animations.Jump"/>
    /// or <see cref="MainManager.Animations.Fall"/>. A <c>b</c> suffix is added to the underlying state name.
    /// </summary>
    Back,

    /// <summary>
    /// Same as <see cref="Back"/>, but only played while the entity is in ice. A <c>bi</c> suffix is added to the
    /// underlying state name.
    /// </summary>
    BackInIce,

    /// <summary>
    /// Played when the entity is in ice. An <c>i</c> suffix is added to the underlying state name. This is the only variant
    /// the base game supports playing on custom playable animstates (numbers of 100 and above).
    /// </summary>
    InIce
}

/// <summary>
/// A collection of animstates used by <see cref="AnimIdController"/> to conveniently address animstates by
/// <see cref="MainManager.Animations"/>, <see cref="int"/> or <see cref="string"/> with optional <see cref="AnimstateVariant"/>.
/// See the <see cref="AnimIdController.Animstates"/> documentation to learn more about the addressing schemes.
/// </summary>
public sealed class AnimstateCollection : IDictionary<string, AnimatorState>
{
    private readonly HashSet<AnimatorState> _allStatesInCollections = [];
    private readonly Dictionary<string, AnimatorState> _animstates = [];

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

    public int Count => _animstates.Count;
    public bool IsReadOnly => false;
    public ICollection<string> Keys => _animstates.Keys;
    public ICollection<AnimatorState> Values => _animstates.Values;

    public AnimatorState this[string key]
    {
        get => _animstates[key];
        set => SetOrAddWithStringKey(key, value, false);
    }

    /// <summary>
    /// Gets or sets the animstate with the specified state number with a variant of <see cref="AnimstateVariant.None"/>.
    /// <see cref="key"/> must either be 100+ or match a <see cref="MainManager.Animations"/> element.
    /// </summary>
    /// <param name="key">The state number to get or set (variant less version).</param>
    /// <returns>The matching animstate (variant less version)</returns>
    public AnimatorState this[int key]
    {
        get => _animstates[key.ToString()];
        set => SetOrAddWithIntKey(key, value, AnimstateVariant.None, false);
    }

    /// <summary>
    /// Gets or sets the animstate with the specified state number and variant. <see cref="key"/> must either be 100+
    /// or match a <see cref="MainManager.Animations"/> element.
    /// </summary>
    /// <param name="key">The state number to get or set.</param>
    /// <param name="variant">The variant of the associated state number.</param>
    /// <returns>The matching animstate.</returns>
    public AnimatorState this[int key, AnimstateVariant variant]
    {
        get
        {
            string keyName = AppendVariantString(key.ToString(), variant);
            return _animstates[keyName];
        }
        set => SetOrAddWithIntKey(key, value, variant, false);
    }

    /// <summary>
    /// Gets or sets the animstate with the specified standard animation with a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The standard animation to get or set (variant less version).</param>
    /// <returns>The matching animstate (variant less version)</returns>
    public AnimatorState this[MainManager.Animations key]
    {
        get => _animstates[StandardAnimationsNames[(int)key]];
        set => SetOrAddWithAnimationsKey(key, value, AnimstateVariant.None, false);
    }

    /// <summary>
    /// Gets or sets the animstate with the specified standard animation and variant.
    /// </summary>
    /// <param name="key">The standard animation to get or set.</param>
    /// <param name="variant">The variant of the standard animation to get or set.</param>
    /// <returns>The matching animstate with the specified variant.</returns>
    public AnimatorState this[MainManager.Animations key, AnimstateVariant variant]
    {
        get
        {
            string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
            return _animstates[keyName];
        }
        set => SetOrAddWithAnimationsKey(key, value, variant, false);
    }

    public IEnumerator<KeyValuePair<string, AnimatorState>> GetEnumerator() => _animstates.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(KeyValuePair<string, AnimatorState> item) => _animstates.Contains(item);

    public bool ContainsKey(string key) => _animstates.ContainsKey(key);

    /// <summary>
    /// Determines whether the collection contains a specified state number with a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The state number to locate its variant less version.</param>
    /// <returns>True if the collection contains the state number (variant less version); otherwise, false.</returns>
    public bool ContainsKey(int key) => _animstates.ContainsKey(key.ToString());

    /// <summary>
    /// Determines whether the collection contains a specified state number with any <see cref="AnimstateVariant"/>.
    /// </summary>
    /// <param name="key">The state number to locate regardless of its variant.</param>
    /// <returns>True if the collection contains the state number in any variant; otherwise, false.</returns>
    public bool ContainsKeyAnyVariant(int key)
    {
        string keyName = key.ToString();
        return _animstates.ContainsKey(keyName) ||
               VariantToSuffix.Values.Any(suffix => _animstates.ContainsKey(keyName + suffix));
    }

    /// <summary>
    /// Determines whether the collection contains an animstate with the specified state number and variant.
    /// </summary>
    /// <param name="key">The state number to locate.</param>
    /// <param name="variant">The variant of the state number to locate.</param>
    /// <returns>True if the collection contains the state number and variant; otherwise, false.</returns>
    public bool ContainsKey(int key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return _animstates.ContainsKey(keyName);
    }

    /// <summary>
    /// Determines whether the collection contains a specified standard animation with a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The standard animation to locate its variant less version.</param>
    /// <returns>True if the collection contains the standard animation (variant less version); otherwise, false.</returns>
    public bool ContainsKey(MainManager.Animations key) =>
        _animstates.ContainsKey(StandardAnimationsNames[(int)key]);

    /// <summary>
    /// Determines whether the collection contains a specified standard animation with any <see cref="AnimstateVariant"/>.
    /// </summary>
    /// <param name="key">The standard animation to locate regardless of its variant.</param>
    /// <returns>True if the collection contains the standard animation in any variant; otherwise, false.</returns>
    public bool ContainsKeyAnyVariant(MainManager.Animations key)
    {
        string keyName = StandardAnimationsNames[(int)key];
        return _animstates.ContainsKey(keyName) ||
               VariantToSuffix.Values.Any(suffix => _animstates.ContainsKey(keyName + suffix));
    }

    /// <summary>
    /// Determines whether the collection contains an animstate with the specified standard animation and variant.
    /// </summary>
    /// <param name="key">The standard animation to locate.</param>
    /// <param name="variant">The variant of standard animation to locate.</param>
    /// <returns>True if the collection contains the standard animation and variant; otherwise, false.</returns>
    public bool ContainsKey(MainManager.Animations key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return _animstates.ContainsKey(keyName);
    }

    public bool TryGetValue(string key, [UnscopedRef] out AnimatorState value) =>
        _animstates.TryGetValue(key, out value);

    /// <summary>
    /// Gets the value associated with the specified state number with a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The state number (variant less version) whose value to get.</param>
    /// <param name="value">When this method returns, the animstate associated with the specified state number (variant less version),
    /// if the state number (variant less version) is found; otherwise, null. This parameter is passed uninitialized.</param>
    /// <returns>True if the collection contains the state number (variant less version); otherwise, false.</returns>
    public bool TryGetValue(int key, [UnscopedRef] out AnimatorState value) =>
        _animstates.TryGetValue(key.ToString(), out value);

    /// <summary>
    /// Gets the value associated with the specified state number and variant.
    /// </summary>
    /// <param name="key">The state number whose value to get.</param>
    /// <param name="variant">The variant of the state number whose value to get.</param>
    /// <param name="value">When this method returns, the animstate associated with the specified state number with variant,
    /// if it is found; otherwise, null. This parameter is passed uninitialized.</param>
    /// <returns>True if the collection contains the state number with variant; otherwise, false.</returns>
    public bool TryGetValue(int key, AnimstateVariant variant, [UnscopedRef] out AnimatorState value)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return _animstates.TryGetValue(keyName, out value);
    }

    /// <summary>
    /// Gets the value associated with the specified standard animation with a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The standard animation (variant less version) whose value to get.</param>
    /// <param name="value">When this method returns, the animstate associated with the specified standard animation (variant less version),
    /// if the standard animation (variant less version) is found; otherwise, null. This parameter is passed uninitialized.</param>
    /// <returns>True if the collection contains the standard animation (variant less version); otherwise, false.</returns>
    public bool TryGetValue(MainManager.Animations key, [UnscopedRef] out AnimatorState value) =>
        _animstates.TryGetValue(StandardAnimationsNames[(int)key], out value);

    /// <summary>
    /// Gets the value associated with the specified standard animation and variant.
    /// </summary>
    /// <param name="key">The standard animation whose value to get.</param>
    /// <param name="variant">The variant of the standard animation whose value to get.</param>
    /// <param name="value">When this method returns, the animstate associated with the specified standard animation with variant,
    /// if it is found; otherwise, null. This parameter is passed uninitialized.</param>
    /// <returns>True if the collection contains the standard animation with variant; otherwise, false.</returns>
    public bool TryGetValue(MainManager.Animations key, AnimstateVariant variant, [UnscopedRef] out AnimatorState value)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return _animstates.TryGetValue(keyName, out value);
    }

    public void CopyTo(KeyValuePair<string, AnimatorState>[] array, int arrayIndex)
    {
        int index = arrayIndex;
        foreach (KeyValuePair<string, AnimatorState> animatorState in _animstates)
        {
            array[index] = animatorState;
            index++;
        }
    }

    public void Add(KeyValuePair<string, AnimatorState> item)
    {
        AnimatorState state = item.Value;
        if (_allStatesInCollections.Contains(item.Value))
            state = item.Value.Clone();

        _animstates.Add(item.Key, state);
        _allStatesInCollections.Add(state);
    }

    public void Add(string key, AnimatorState value) => SetOrAddWithStringKey(key, value, true);

    /// <summary>
    /// Adds an animstate with the provided state number and value that will have a variant of <see cref="AnimstateVariant.None"/>.
    /// <see cref="key"/> must either be 100+ or match a <see cref="MainManager.Animations"/> element.
    /// </summary>
    /// <param name="key">The state number (variant less version) to add.</param>
    /// <param name="value">The animstate value to add.</param>
    /// <exception cref="ArgumentException">An animstate already exists with the same state number (variant less version).</exception>
    public void Add(int key, AnimatorState value) => SetOrAddWithIntKey(key, value, AnimstateVariant.None, true);

    /// <summary>
    /// Adds an animstate with the provided state number and value that will have a specified variant.
    /// <see cref="key"/> must either be 100+ or match a <see cref="MainManager.Animations"/> element.
    /// </summary>
    /// <param name="key">The state number to add.</param>
    /// <param name="variant">The variant of the state number to add.</param>
    /// <param name="value">The animstate value to add.</param>
    /// <exception cref="ArgumentException">An animstate already exists with the same state number and variant.</exception>
    public void Add(int key, AnimstateVariant variant, AnimatorState value) =>
        SetOrAddWithIntKey(key, value, variant, true);

    /// <summary>
    /// Adds an animstate with the provided standard animation and value that will have a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The standard animation (variant less version) to add.</param>
    /// <param name="value">The animstate value to add.</param>
    /// <exception cref="ArgumentException">An animstate already exists with the same standard animation (variant less version).</exception>
    public void Add(MainManager.Animations key, AnimatorState value) =>
        SetOrAddWithAnimationsKey(key, value, AnimstateVariant.None, true);

    /// <summary>
    /// Adds an animstate with the provided standard animation and value that will have a specified variant.
    /// </summary>
    /// <param name="key">The standard animation to add.</param>
    /// <param name="variant">The variant of the standard animation to add.</param>
    /// <param name="value">The animstate value to add.</param>
    /// <exception cref="ArgumentException">An animstate already exists with the same standard animation and variant.</exception>
    public void Add(MainManager.Animations key, AnimstateVariant variant, AnimatorState value) =>
        SetOrAddWithAnimationsKey(key, value, variant, true);

    public bool Remove(KeyValuePair<string, AnimatorState> item) => RemoveWithStringKey(item.Key);
    public bool Remove(string key) => RemoveWithStringKey(key);

    /// <summary>
    /// Removes the animstate with the specified state number and a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The state number (variant less version) of the animstate to remove.</param>
    /// <returns>true if the animstate is successfully removed; otherwise, false. This method also returns false if the
    /// state number (variant less version) was not found in this collection.</returns>
    public bool Remove(int key) => RemoveWithStringKey(key.ToString());

    /// <summary>
    /// Removes the animstate with the specified state number and variant.
    /// </summary>
    /// <param name="key">The state number of the animstate to remove.</param>
    /// <param name="variant">The variant of the animstate to remove.</param>
    /// <returns>true if the animstate is successfully removed; otherwise, false. This method also returns false if the
    /// state number with variant was not found in this collection.</returns>
    public bool Remove(int key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(key.ToString(), variant);
        return RemoveWithStringKey(keyName);
    }

    /// <summary>
    /// Removes the animstate with the specified standard animation and a variant of <see cref="AnimstateVariant.None"/>.
    /// </summary>
    /// <param name="key">The standard animation (variant less version) of the animstate to remove.</param>
    /// <returns>true if the animstate is successfully removed; otherwise, false. This method also returns false if the
    /// standard animation (variant less version) was not found in this collection.</returns>
    public bool Remove(MainManager.Animations key) => RemoveWithStringKey(StandardAnimationsNames[(int)key]);

    /// <summary>
    /// Removes the animstate with the specified standard animation and variant.
    /// </summary>
    /// <param name="key">The standard animation of the animstate to remove.</param>
    /// <param name="variant">The variant of the animstate to remove.</param>
    /// <returns>true if the animstate is successfully removed; otherwise, false. This method also returns false if the
    /// standard animation with variant was not found in this collection.</returns>
    public bool Remove(MainManager.Animations key, AnimstateVariant variant)
    {
        string keyName = AppendVariantString(StandardAnimationsNames[(int)key], variant);
        return RemoveWithStringKey(keyName);
    }

    public void Clear()
    {
        _allStatesInCollections.Clear();
        _animstates.Clear();
    }

    private bool RemoveWithStringKey(string key)
    {
        if (_animstates.TryGetValue(key, out AnimatorState existingState))
            _allStatesInCollections.Remove(existingState);
        return _animstates.Remove(key);
    }

    private void SetOrAddWithStringKey(string key, AnimatorState value, bool add)
    {
        AnimatorState existingState = null!;
        bool isEdit = !add && _animstates.TryGetValue(key, out existingState);
        if (isEdit)
            _allStatesInCollections.Remove(existingState);

        AnimatorState state = value;
        if (_allStatesInCollections.Contains(value))
            state = value.Clone();

        if (add)
            _animstates.Add(key, state);
        else
            _animstates[key] = state;

        _allStatesInCollections.Add(state);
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
            SetOrAddWithStringKey(keyName, value, add);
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
        SetOrAddWithStringKey(keyName, value, add);
    }

    private static string AppendVariantString(string keyName, AnimstateVariant variant)
    {
        return variant != AnimstateVariant.None
            ? keyName + VariantToSuffix[variant]
            : keyName;
    }

    internal static string MakeStringKeyFromStandardAnimationAndVariant(
        MainManager.Animations animation,
        AnimstateVariant variant)
    {
        string baseName = animation.ToString();
        return variant != AnimstateVariant.None
            ? baseName + VariantToSuffix[variant]
            : baseName;
    }
}