using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

namespace VenusRootLoader.Api.Unity.AnimationClip;

public sealed class EditableAnimationClip
{
    internal long PathIdInBundle { get; init; }
    public string Name { get; }

    public EditableAnimationClip(string name) => Name = name;

    public List<EditableAnimationCurve> AnimationCurves { get; } = [];

    internal Lazy<List<EditableAnimationCurve>> FilteredCurves => new(() =>
        [.. AnimationCurves.Where(x => x.GetKeyFrameTimes().Count > 0)]);

    public List<EditableAnimationEvent> Events { get; } = [];
    public bool Loop { get; set; } = true;
}