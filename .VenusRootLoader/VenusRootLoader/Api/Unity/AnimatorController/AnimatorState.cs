using AssetsTools.NET;
using AssetsTools.NET.Extra;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

/// <summary>
/// A deserialized Unity AnimatorController's state.
/// </summary>
public sealed class AnimatorState
{
    /// <summary>
    /// The animation clip associated with this state. If this is null, the state has no motion backing it.
    /// </summary>
    public EditableAnimationClip? Clip { get; set; }

    /// <summary>
    /// Creates a new animator state for a Unity's AnimatorController
    /// </summary>
    /// <param name="editableAnimationClip">The animation clip associated with this state. If null, no motion will be
    /// associated with this state.</param>
    public AnimatorState(EditableAnimationClip? editableAnimationClip)
    {
        Clip = editableAnimationClip;
    }

    /// <summary>
    /// Deeply clone this animator state.
    /// </summary>
    /// <returns>A new instance of animator state deeply cloned from this one.</returns>
    public AnimatorState Clone()
    {
        AnimatorState state = new(Clip);
        state.WriteDefaultValues = WriteDefaultValues;
        foreach (AnimatorTransition transition in Transitions)
        {
            AnimatorTransition transitionClone = new(transition.DestinationState);
            transitionClone.ExitTime = transition.ExitTime;
            transitionClone.TransitionDuration = transition.TransitionDuration;
            transitionClone.TransitionOffset = transition.TransitionOffset;
            foreach (AnimatorCondition condition in transition.Conditions)
            {
                AnimatorCondition cloneCondition = new(
                    condition.Parameter,
                    condition.Mode,
                    condition.FloatValueThreshold);
                transitionClone.Conditions.Add(cloneCondition);
            }

            state.Transitions.Add(transitionClone);
        }

        return state;
    }

    /// <summary>
    /// The transitions defined in this state which can lead to other states being played on the same controller.
    /// </summary>
    public List<AnimatorTransition> Transitions { get; } = [];

    /// <summary>
    /// Whether to write default values to properties not being animated when not specified. The default is true.
    /// </summary>
    public bool WriteDefaultValues { get; set; } = true;

    internal static AnimatorState ReadFromSerialized(
        AssetTypeValueField stateData,
        List<EditableAnimationClip> clipsInController)
    {
        AssetTypeValueField blendTreeArray = stateData["m_BlendTreeConstantArray"]["Array"];
        bool hasClip = blendTreeArray.AsArray.size > 0;
        uint? clipId = hasClip
            ? blendTreeArray[0]["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt
            : null;
        AnimatorState state = new(hasClip ? clipsInController[(int)clipId!.Value] : null)
        {
            WriteDefaultValues = stateData["m_WriteDefaultValues"].AsBool,
        };
        return state;
    }

    internal void SerializeToUnity(
        string name,
        AssetTypeValueField stateData,
        Dictionary<AnimatorState, (uint Index, string Name)> statesToIdentifiers,
        Dictionary<AnimatorParameter, string> parametersToNames,
        AssetTypeValueField blendTreeConstantPrototype,
        IDictionary<uint, string> tosEntries,
        List<EditableAnimationClip> orderedClips,
        HashSet<AssetPPtr> assetDependencies,
        Action<EditableAnimationClip, HashSet<AssetPPtr>> serializeAndAddClipToUnity)
    {
        uint crc32Name = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(name));
        // There's only one layer used: Base Layer.
        string statePath = $"Base Layer.{name}";
        uint crc32Path = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(statePath));
        tosEntries[crc32Name] = name;
        tosEntries[crc32Path] = statePath;
        stateData["m_NameID"].AsUInt = crc32Name;
        stateData["m_PathID"].AsUInt = crc32Path;
        stateData["m_FullPathID"].AsUInt = crc32Path;

        stateData["m_Speed"].AsFloat = 1f;
        stateData["m_WriteDefaultValues"].AsBool = WriteDefaultValues;
        // This isn't editable in the Unity Editor, but it is always pulling the value of the clip in the base game which is editable.
        stateData["m_Loop"].AsBool = Clip is null || Clip.PlayOnLoop || Clip.FilteredCurves.Value.Count == 0;

        AssetTypeValueField blendTreeConstantIndexArray = stateData["m_BlendTreeConstantIndexArray"]["Array"];
        AssetTypeValueField blendTreeConstantIndex =
            ValueBuilder.DefaultValueFieldFromArrayTemplate(blendTreeConstantIndexArray);
        blendTreeConstantIndex.AsInt = Clip is not null ? 0 : -1;
        blendTreeConstantIndexArray.Children.Add(blendTreeConstantIndex);

        if (Clip is not null)
        {
            serializeAndAddClipToUnity(Clip, assetDependencies);

            AssetTypeValueField blendTreeConstantArray = stateData["m_BlendTreeConstantArray"]["Array"];
            AssetTypeValueField blendTreeConstantClone = blendTreeConstantPrototype.Clone();
            blendTreeConstantClone["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt =
                (uint)orderedClips.Count;
            blendTreeConstantArray.Children.Add(blendTreeConstantClone);

            orderedClips.Add(Clip);
        }

        AssetTypeValueField transitions = stateData["m_TransitionConstantArray"]["Array"];
        foreach (AnimatorTransition transition in Transitions)
        {
            AssetTypeValueField transitionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(transitions);
            transition.SerializeToUnity(
                transitionData["data"],
                this,
                statesToIdentifiers,
                parametersToNames,
                statePath,
                tosEntries);
            transitions.Children.Add(transitionData);
        }
    }
}