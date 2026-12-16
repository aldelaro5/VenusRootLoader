using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public sealed class AnimIdAnimatedSpriteRendering : AnimIdRenderingScheme
{
    public AnimIdController? DefaultAnimatorController
    {
        get => Controller;
        set => Controller = value;
    }

    public bool ForceDisableBackAnimstates
    {
        get => NoBackAnimstates;
        set => NoBackAnimstates = value;
    }

    public AnimIdAnimatedSpriteRendering(AnimIdController defaultAnimatorController)
        : base(defaultAnimatorController, null)
    {
    }
}