using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

namespace VenusRootLoader.Api.Unity.AnimationClip;

public sealed class EditableAnimationClip
{
    public string Name { get; }
    internal long PathIdInBundle { get; init; }

    public EditableAnimationClip(string name) => Name = name;

    public List<EditableAnimationCurve> AnimationCurves { get; } = [];

    internal Lazy<List<EditableAnimationCurve>> FilteredCurves => new(() =>
        [.. AnimationCurves.Where(x => x.KeyFrames.Count > 0)]);

    public List<EditableAnimationEvent> Events { get; } = [];
    public bool PlayOnLoop { get; set; } = true;
}