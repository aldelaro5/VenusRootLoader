using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class AnimatorTransition
{
    public AnimatorState DestinationState { get; set; }

    public AnimatorTransition(AnimatorState destinationState) => DestinationState = destinationState;

    public List<AnimatorCondition> Conditions { get; } = [];
    public float TransitionDuration { get; set; }
    public float TransitionOffset { get; set; }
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