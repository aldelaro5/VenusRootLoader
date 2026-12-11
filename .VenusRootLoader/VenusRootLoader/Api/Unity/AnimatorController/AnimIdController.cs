using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class AnimIdController
{
    internal long PathIdInBundle { get; init; }

    public AnimstateCollection Animstates { get; } = [];
    public Dictionary<string, AnimatorParameter> Parameters { get; } = [];
}