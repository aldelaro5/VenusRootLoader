using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Unity.SerializedAssets;

internal sealed partial class SerializedAssetsManager
{
    public void SerializeAllControllersToAssetBundle()
    {
        foreach (AnimIdLeaf animIdLeaf in _animIdLeavesRegistry)
        {
            if (animIdLeaf.DefaultAnimatorController is null)
                continue;

            AssetTypeValueField newController = ControllerPrototype.Clone();
            SerializeControllerToUnity(animIdLeaf.DefaultAnimatorController, newController);
            AssetFileInfo newFileInfo = AssetFileInfo.Create(
                VenusRootLoaderAssetsFile,
                animIdLeaf.DefaultAnimatorController.OriginalPathId,
                (int)AssetClassID.AnimatorController,
                AssetsManager.ClassDatabase)!;
            newFileInfo.SetNewData(newController);
            VenusRootLoaderAssetsFile.AssetInfos.Add(newFileInfo);
        }
    }

    private static void SerializeControllerToUnity(
        EditableAnimatorController editableController,
        AssetTypeValueField newController)
    {
        newController["m_Name"].AsString = editableController.NamedId;
        newController["m_ControllerSize"].AsUInt =
            (uint)(592 + editableController.AnimationStates.Sum(x =>
                           (x.Value.Clip is not null ? 296 : 144) +
                           x.Value.Transitions.Sum(y => 80 + y.Conditions.Count * 32))
                       + editableController.Parameters.Values.Sum(x => x is EditableBoolAnimatorParameter ? 17 : 20));

        SortedDictionary<uint, string> tosEntries = new()
        {
            [0] = "",
            [756556552] = "Base Layer",
            [2105523844] = "GravityWeight"
        };

        AssetTypeValueField controller = newController["m_Controller"];
        AssetTypeValueField parameters = controller["m_Values"]["data"]["m_ValueArray"]["Array"];

        AssetTypeValueField defaultValuesData = controller["m_DefaultValues"]["data"];
        AssetTypeValueField floatDefaultValues = defaultValuesData["m_FloatValues"]["Array"];
        AssetTypeValueField intDefaultValues = defaultValuesData["m_IntValues"]["Array"];
        AssetTypeValueField boolDefaultValues = defaultValuesData["m_BoolValues"]["Array"];

        foreach (KeyValuePair<string, EditableAnimatorParameter> parameter in editableController.Parameters)
        {
            AssetTypeValueField parameterData = ValueBuilder.DefaultValueFieldFromArrayTemplate(parameters);
            parameter.Value.SerializeToUnity(
                parameter.Key,
                parameterData,
                floatDefaultValues,
                intDefaultValues,
                boolDefaultValues,
                tosEntries);
            parameters.Children.Add(parameterData);
        }

        AssetTypeValueField states =
            controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        Dictionary<EditableAnimatorState, int> statesToIndex = editableController.AnimationStates.Values
            .Select((x, i) => new
            {
                x,
                i
            })
            .ToDictionary(x => x.x, x => x.i);
        List<EditableAnimationClip> orderedClips = [];
        foreach (EditableAnimatorState state in editableController.AnimationStates.Values)
        {
            AssetTypeValueField stateData = ValueBuilder.DefaultValueFieldFromArrayTemplate(states);
            // state.SerializeStateToUnity(
            //     stateData["data"],
            //     statesToIndex,
            //     blendTreeConstantPrototype,
            //     tos,
            //     orderedClips,
            //     clipPrototype,
            //     newFile,
            //     classDatabaseFile);
            states.Children.Add(stateData);
        }

        AssetTypeValueField animationClips = newController["m_AnimationClips"]["Array"];
        foreach (EditableAnimationClip animationClip in orderedClips)
        {
            AssetTypeValueField newClip = ValueBuilder.DefaultValueFieldFromArrayTemplate(animationClips);
            newClip["m_FileID"].AsInt = 0;
            newClip["m_PathID"].AsLong = animationClip.OriginalPathId;
            animationClips.Children.Add(newClip);
        }

        AssetTypeValueField tos = newController["m_TOS"]["Array"];
        foreach (KeyValuePair<uint, string> tosEntry in tosEntries)
        {
            AssetTypeValueField newEntry = ValueBuilder.DefaultValueFieldFromArrayTemplate(tos);
            newEntry["first"].AsUInt = tosEntry.Key;
            newEntry["second"].AsString = tosEntry.Value;
            tos.Children.Add(newEntry);
        }
    }
}