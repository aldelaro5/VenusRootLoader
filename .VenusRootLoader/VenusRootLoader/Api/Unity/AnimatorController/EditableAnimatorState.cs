using AssetsTools.NET;
using AssetsTools.NET.Extra;
using UnityEngine;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public sealed class EditableAnimatorState
{
    public EditableAnimationClip? Clip { get; set; }

    internal EditableAnimatorState(EditableAnimationClip? editableAnimationClip)
    {
        Clip = editableAnimationClip;
    }

    public List<EditableAnimatorTransition> Transitions { get; } = [];
    public bool WriteDefaultValuesToNonAnimatedProperties { get; set; } = true;

    internal static EditableAnimatorState ReadFromSerialized(
        AssetTypeValueField stateData,
        List<EditableAnimationClip> clipsInController)
    {
        AssetTypeValueField blendTreeArray = stateData["m_BlendTreeConstantArray"]["Array"];
        bool hasClip = blendTreeArray.AsArray.size > 0;
        uint? clipId = hasClip
            ? blendTreeArray[0]["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt
            : null;
        EditableAnimatorState editableState = new(hasClip ? clipsInController[(int)clipId!.Value] : null)
        {
            WriteDefaultValuesToNonAnimatedProperties = stateData["m_WriteDefaultValues"].AsBool,
        };
        return editableState;
    }

    internal void SerializeToUnity(
        string name,
        AssetTypeValueField stateData,
        Dictionary<EditableAnimatorState, (uint Index, string Name)> statesToIdentifiers,
        Dictionary<EditableAnimatorParameter, string> parametersToNames,
        AssetTypeValueField blendTreeConstantPrototype,
        IDictionary<uint, string> tosEntries,
        List<EditableAnimationClip> orderedClips,
        HashSet<AssetPPtr> assetDependencies,
        Action<EditableAnimationClip, HashSet<AssetPPtr>> serializeAndAddClipToUnity)
    {
        uint crc32Name = Crc32Algorithm.HashUtf8(name);
        string statePath = $"Base Layer.{name}";
        uint crc32Path = Crc32Algorithm.HashUtf8(statePath);
        tosEntries[crc32Name] = name;
        tosEntries[crc32Path] = statePath;
        stateData["m_NameID"].AsUInt = crc32Name;
        stateData["m_PathID"].AsUInt = crc32Path;
        stateData["m_FullPathID"].AsUInt = crc32Path;

        stateData["m_Speed"].AsFloat = 1f;
        stateData["m_WriteDefaultValues"].AsBool = WriteDefaultValuesToNonAnimatedProperties;
        stateData["m_Loop"].AsBool = Clip is null || Clip.Loop || Clip.FilteredCurves.Value.Count == 0;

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
        foreach (EditableAnimatorTransition transition in Transitions)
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