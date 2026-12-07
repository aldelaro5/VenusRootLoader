namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class EditableAnimatorController
{
    internal long OriginalPathId { get; init; }

    public Dictionary<string, EditableAnimatorState> AnimationStates { get; } = [];
    public Dictionary<string, EditableAnimatorParameter> Parameters { get; } = [];
}