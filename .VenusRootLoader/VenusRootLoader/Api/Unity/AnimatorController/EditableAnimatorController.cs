namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class EditableAnimatorController
{
    internal long OriginalPathId { get; set; }
    public string NamedId { get; }
    internal EditableAnimatorController(string namedId) => NamedId = namedId;

    public Dictionary<string, EditableAnimatorState> AnimationStates { get; } = [];
    public Dictionary<string, EditableAnimatorParameter> Parameters { get; } = [];
}