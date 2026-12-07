using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class EditableAnimatorTransition
{
    public EditableAnimatorState DestinationState { get; set; }

    public EditableAnimatorTransition(EditableAnimatorState destinationState) => DestinationState = destinationState;

    public List<EditableAnimatorCondition> Conditions { get; } = [];
    public float TransitionDuration { get; set; }
    public float TransitionOffset { get; set; }
    public float ExitTime { get; set; }

    internal static EditableAnimatorTransition ReadFromSerialized(
        AssetTypeValueField transition,
        Dictionary<int, EditableAnimatorState> statesByIndexes,
        Dictionary<uint, EditableAnimatorParameter> parametersByCrc32)
    {
        AssetTypeValueField transitionData = transition["data"];
        uint destinationStateIndex = transitionData["m_DestinationState"].AsUInt;
        EditableAnimatorTransition editableTransition = new(statesByIndexes[(int)destinationStateIndex])
        {
            TransitionDuration = transitionData["m_TransitionDuration"].AsFloat,
            TransitionOffset = transitionData["m_TransitionOffset"].AsFloat,
            ExitTime = transitionData["m_ExitTime"].AsFloat
        };

        AssetTypeValueField conditions = transitionData["m_ConditionConstantArray"]["Array"];
        foreach (AssetTypeValueField condition in conditions)
        {
            EditableAnimatorCondition editableCondition =
                EditableAnimatorCondition.ReadFromSerialized(parametersByCrc32, condition);
            editableTransition.Conditions.Add(editableCondition);
        }

        return editableTransition;
    }

    internal void SerializeToUnity(
        AssetTypeValueField transitionData,
        EditableAnimatorState state,
        Dictionary<EditableAnimatorState, (uint Index, string Name)> statesToIdentifiers,
        Dictionary<EditableAnimatorParameter, string> parametersToNames,
        string statePath,
        IDictionary<uint, string> tosEntries)
    {
        (uint Index, string Name) destinationStateIdentifiers = statesToIdentifiers[DestinationState];
        (uint Index, string Name) sourceStateIdentifiers = statesToIdentifiers[state];
        transitionData["m_DestinationState"].AsUInt = destinationStateIdentifiers.Index;

        string transitionPath = $"{statePath} -> Base Layer.{destinationStateIdentifiers.Name}";
        uint crc32TransitionPath = Crc32Algorithm.HashUtf8(transitionPath);
        transitionData["m_FullPathID"].AsUInt = crc32TransitionPath;
        tosEntries[crc32TransitionPath] = transitionPath;

        string transitionName = $"{sourceStateIdentifiers.Name} -> {destinationStateIdentifiers.Name}";
        uint crc32TransitionName = Crc32Algorithm.HashUtf8(transitionName);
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
        foreach (EditableAnimatorCondition condition in Conditions)
        {
            AssetTypeValueField conditionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(conditions);
            condition.SerializeToUnity(conditionData["data"], parametersToNames);
            conditions.Children.Add(conditionData);
        }
    }
}