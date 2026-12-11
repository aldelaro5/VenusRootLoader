using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class EditableAnimatorController
{
    internal long PathIdInBundle { get; init; }

    public Dictionary<string, AnimatorState> States { get; } = [];
    public Dictionary<string, AnimatorParameter> Parameters { get; } = [];
}