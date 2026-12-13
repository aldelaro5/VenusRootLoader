using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

/// <summary>
/// A deserialized Unity animator transition used in <see cref="AnimatorState"/>.
/// </summary>
public sealed class AnimatorTransition
{
    /// <summary>
    /// The state to transition to. This must be defined in the same controller as this transition.
    /// </summary>
    public AnimatorState DestinationState { get; set; }

    /// <summary>
    /// Creates a new animator transition for use in an <see cref="AnimatorState"/>.
    /// </summary>
    /// <param name="destinationState">The state to transition to. This must be defined in the same controller as this transition.</param>
    public AnimatorTransition(AnimatorState destinationState) => DestinationState = destinationState;

    /// <summary>
    /// The conditions that all must be met in order for the transition to occur.
    /// </summary>
    public List<AnimatorCondition> Conditions { get; } = [];

    /// <summary>
    /// The duration of the transition in seconds. If this is 0, the transition happens instantly.
    /// </summary>
    public float TransitionDuration { get; set; }

    /// <summary>
    /// The moment in normalized time (between 0.0 and 1.0) to start playing the <see cref="DestinationState"/> when the
    /// transition starts. This is most commonly 0 which makes the transition play from the start.
    /// </summary>
    public float TransitionOffset { get; set; }

    /// <summary>
    /// The moment in normalized time (between 0.0 and 1.0) to start the transition. This is most commonly 0 which makes
    /// the transition starts immediately.
    /// </summary>
    public float ExitTime { get; set; }

    internal static AnimatorTransition ReadFromSerialized(
        AssetTypeValueField transition,
        Dictionary<int, AnimatorState> statesByIndexes,
        Dictionary<uint, AnimatorParameter> parametersByCrc32)
    {
        AssetTypeValueField transitionData = transition["data"];
        uint destinationStateIndex = transitionData["m_DestinationState"].AsUInt;
        AnimatorTransition newTransition = new(statesByIndexes[(int)destinationStateIndex])
        {
            TransitionDuration = transitionData["m_TransitionDuration"].AsFloat,
            TransitionOffset = transitionData["m_TransitionOffset"].AsFloat,
            ExitTime = transitionData["m_ExitTime"].AsFloat
        };

        AssetTypeValueField conditions = transitionData["m_ConditionConstantArray"]["Array"];
        foreach (AssetTypeValueField condition in conditions)
        {
            AnimatorCondition newCondition = AnimatorCondition.ReadFromSerialized(parametersByCrc32, condition);
            newTransition.Conditions.Add(newCondition);
        }

        return newTransition;
    }

    internal void SerializeToUnity(
        AssetTypeValueField transitionData,
        AnimatorState state,
        Dictionary<AnimatorState, (uint Index, string Name)> statesToIdentifiers,
        Dictionary<AnimatorParameter, string> parametersToNames,
        string statePath,
        IDictionary<uint, string> tosEntries)
    {
        if (!statesToIdentifiers.TryGetValue(
                DestinationState,
                out (uint Index, string Name) destinationStateIdentifiers))
        {
            ThrowHelper.ThrowInvalidOperationException(
                "The destination state on this transition does not exist on this controller.");
        }

        (uint Index, string Name) sourceStateIdentifiers = statesToIdentifiers[state];
        transitionData["m_DestinationState"].AsUInt = destinationStateIdentifiers.Index;

        // There's only one layer used: Base Layer.
        string transitionPath = $"{statePath} -> Base Layer.{destinationStateIdentifiers.Name}";
        uint crc32TransitionPath = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(transitionPath));
        transitionData["m_FullPathID"].AsUInt = crc32TransitionPath;
        tosEntries[crc32TransitionPath] = transitionPath;

        string transitionName = $"{sourceStateIdentifiers.Name} -> {destinationStateIdentifiers.Name}";
        uint crc32TransitionName = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(transitionName));
        transitionData["m_ID"].AsUInt = crc32TransitionName;
        tosEntries[crc32TransitionName] = transitionName;

        transitionData["m_TransitionDuration"].AsFloat = TransitionDuration;
        transitionData["m_TransitionOffset"].AsFloat = TransitionOffset;
        transitionData["m_ExitTime"].AsFloat = ExitTime;
        transitionData["m_HasExitTime"].AsBool = true;
        transitionData["m_HasFixedDuration"].AsBool = true;
        transitionData["m_OrderedInterruption"].AsBool = true;
        transitionData["m_CanTransitionToSelf"].AsBool = true;

        AssetTypeValueField conditions = transitionData["m_ConditionConstantArray"]["Array"];
        foreach (AnimatorCondition condition in Conditions)
        {
            AssetTypeValueField conditionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(conditions);
            condition.SerializeToUnity(conditionData["data"], parametersToNames);
            conditions.Children.Add(conditionData);
        }
    }
}