using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

namespace VenusRootLoader.Api.Unity.AnimationClip;

/// <summary>
/// A deserialized Unity AnimationClip used with deserialized AnimatorController.
/// </summary>
public sealed class EditableAnimationClip
{
    /// <summary>
    /// The name of this clip. This isn't used by the game and is only there for debugging or organization purposes.
    /// </summary>
    public string Name { get; }

    internal long PathIdInBundle { get; init; }

    /// <summary>
    /// Creates a new editable AnimationClip.
    /// </summary>
    /// <param name="name">The name of the clip. This is not used by the game and is only there for organization or
    /// debugging purposes.</param>
    public EditableAnimationClip(string name) => Name = name;

    /// <summary>
    /// The animation curves present in this clip.
    /// </summary>
    public List<EditableAnimationCurve> Curves { get; } = [];

    internal Lazy<List<EditableAnimationCurve>> FilteredCurves => new(() =>
        [.. Curves.Where(x => x.KeyFrames.Count > 0)]);

    /// <summary>
    /// The animation events present in this clip.
    /// </summary>
    public List<EditableAnimationEvent> Events { get; } = [];

    /// <summary>
    /// Whether the clip will play on loop. The default is true.
    /// </summary>
    public bool PlayOnLoop { get; set; } = true;
}