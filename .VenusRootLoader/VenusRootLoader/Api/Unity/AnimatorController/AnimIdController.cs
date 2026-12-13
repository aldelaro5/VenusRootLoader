using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

/// <summary>
/// A deserialized Unity AnimatorController used with an <see cref="AnimIdLeaf"/>.
/// </summary>
public sealed class AnimIdController
{
    /// <summary>
    /// The generated bundle path id assigned to this controller.
    /// </summary>
    internal long PathIdInBundle { get; init; }

    /// <summary>
    /// The animstates present on this controller. They can be addressed by <see cref="MainManager.Animations"/>,
    /// <see cref="int"/> or <see cref="string"/> with optional <see cref="AnimstateVariant"/>.
    /// <p>
    /// There are 3 types of animstates:
    /// <list type="bullet">
    /// <item>Standard animstate: Any <see cref="MainManager.Animations"/> (or their <see cref="int"/> equivalent) which
    /// represents states the game assumes can be present and are automatically played in the appropriate situations.
    /// NOTE: any <see cref="int"/> that doesn't match an <see cref="MainManager.Animations"/> element and is below 100
    /// is considered invalid.</item>
    /// <item>Custom playable animstate: Any <see cref="int"/> of 100 or above which represents states the game does not
    /// assume its presence, but is playable by setting <see cref="EntityControl.animstate"/> to the matching number.</item>
    /// <item>Custom non-playable animstate: Any <see cref="string"/> which doesn't match any of the above
    /// (excluding the <see cref="AnimstateVariant"/> suffix). These animstates cannot be played by changing
    /// <see cref="EntityControl.animstate"/> unless they are manually played on the controller, or they are reached from
    /// an <see cref="AnimatorTransition"/>.</item>
    /// </list>
    /// </p>
    /// </summary>
    public AnimstateCollection Animstates { get; } = [];

    /// <summary>
    /// The parameters this controller have. In the base game, only <see cref="MainManager.AnimIDs.MimicSpider"/>'s controller
    /// uses this Unity feature.
    /// </summary>
    public Dictionary<string, AnimatorParameter> Parameters { get; } = [];
}