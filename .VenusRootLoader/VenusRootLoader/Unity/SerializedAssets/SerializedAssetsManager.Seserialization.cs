using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;
using VenusRootLoader.Api.Unity.AnimatorController;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Unity.SerializedAssets;

// This partial part handles anything related to assets serialization logic.
internal sealed partial class SerializedAssetsManager
{
    // A raw representation of a deserialized curve data inside a keyframe.
    internal sealed class StreamedCurveKey
    {
        public required uint BindingIndex { get; init; }
        public required float InSlope { get; init; }
        public required float OutSlope { get; init; }
        public required float Value { get; init; }
    }

    public void SerializeAllControllersToAssetBundle()
    {
        foreach (AnimIdLeaf animIdLeaf in _animIdLeavesRegistry)
        {
            // Not all AnimIds have a controller. Most commonly, if an AnimId is Object, it doesn't need one, but there
            // are also animIds that are Object with a controller or vice versa.
            if (animIdLeaf.DefaultAnimatorController is null)
                continue;

            string controllerBundlePath =
                $"{ResourcesPaths.RootAnimatorControllersPathPrefix}{animIdLeaf.NamedId}/{animIdLeaf.NamedId}";
            HashSet<AssetPPtr> assetDependencies = [];
            // Clone so we don't change our prototype.
            AssetTypeValueField newController = ControllerPrototype.Clone();
            SerializeControllerToUnity(
                animIdLeaf.NamedId,
                animIdLeaf.DefaultAnimatorController,
                newController,
                assetDependencies);

            AssetFileInfo newFileInfo = AssetFileInfo.Create(
                VenusRootLoaderAssetsFileInstance.file,
                animIdLeaf.DefaultAnimatorController.PathIdInBundle,
                (int)AssetClassID.AnimatorController,
                AssetsManager.ClassDatabase)!;
            newFileInfo.SetNewData(newController);
            VenusRootLoaderAssetsFileInstance.file.AssetInfos.Add(newFileInfo);
            BundleContainer.Add(controllerBundlePath, (new(0, newFileInfo.PathId), assetDependencies));
        }
    }

    private void SerializeControllerToUnity(
        string namedId,
        AnimIdController animIdController,
        AssetTypeValueField newController,
        HashSet<AssetPPtr> assetDependencies)
    {
        // The name matters here because it is what the game will see.
        newController["m_Name"].AsString = namedId;
        newController["m_ControllerSize"].AsUInt = (uint)
            (BaseControllerSize + animIdController.Animstates.Sum(x =>
                                    (x.Value.Clip is not null ? AnimstateWithClipSize : AnimstateWithoutClipSize) +
                                    x.Value.Transitions.Sum(y => AnimationTransitionBaseSize +
                                                                 y.Conditions.Count * AnimationTransitionConditionSize))
                                + animIdController.Parameters.Values.Sum(x => x is AnimatorParameterBool
                                    ? AnimationParameterBoolSize
                                    : AnimationParameterNonBoolSize));

        // The TOS needs to be built as we go, and it contains a CRC32 cache of all strings that appears in the controller.
        // These are always presents in every controller of the game.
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

        foreach (KeyValuePair<string, AnimatorParameter> parameter in animIdController.Parameters)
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
        // We need to compute this because Unity wants to have references of them serialized as indexes in the controller,
        // but we also map their name here for convenience.
        // TODO: Fix a problem when setting a state to another in the collection since it results in duplicate values.
        Dictionary<AnimatorState, (uint Index, string Name)> statesToIdentifiers = animIdController.Animstates
            .Select((x, i) => new
            {
                x,
                i
            })
            .ToDictionary(x => x.x.Value, x => ((uint)x.i, x.x.Key));
        Dictionary<AnimatorParameter, string> parametersToNames = animIdController.Parameters
            .ToDictionary(x => x.Value, x => x.Key);

        // Since Unity references the clips by their array index in the controller, we need to preserve their order.
        List<EditableAnimationClip> orderedClips = [];
        foreach (KeyValuePair<string, AnimatorState> state in animIdController.Animstates)
        {
            AssetTypeValueField stateData = ValueBuilder.DefaultValueFieldFromArrayTemplate(states);
            state.Value.SerializeToUnity(
                state.Key,
                stateData["data"],
                statesToIdentifiers,
                parametersToNames,
                BlendTreeConstantPrototype,
                tosEntries,
                orderedClips,
                assetDependencies,
                SerializeAndAddClipToUnity);
            states.Children.Add(stateData);
        }

        AssetTypeValueField animationClips = newController["m_AnimationClips"]["Array"];
        foreach (EditableAnimationClip animationClip in orderedClips)
        {
            AssetTypeValueField newClip = ValueBuilder.DefaultValueFieldFromArrayTemplate(animationClips);
            // We always place the clips with controllers so the PPtr fileId is always 0 to refer to the current file.
            newClip["m_FileID"].AsInt = 0;
            newClip["m_PathID"].AsLong = animationClip.PathIdInBundle;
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

    private void SerializeAndAddClipToUnity(EditableAnimationClip editableClip, HashSet<AssetPPtr> assetsDependencies)
    {
        AssetTypeValueField newClip = ClipPrototype.Clone();
        SerializeClipToUnity(newClip, editableClip, assetsDependencies);

        AssetFileInfo newFileInfo = AssetFileInfo.Create(
            VenusRootLoaderAssetsFileInstance.file,
            editableClip.PathIdInBundle,
            (int)AssetClassID.AnimationClip,
            AssetsManager.ClassDatabase);
        newFileInfo.SetNewData(newClip);
        VenusRootLoaderAssetsFileInstance.file.AssetInfos.Add(newFileInfo);
        assetsDependencies.Add(new(0, newFileInfo.PathId));
    }

    private AssetPPtr ConvertSpriteAssetReferenceToPPtr(SpriteAssetReference? spriteAssetReference)
    {
        if (spriteAssetReference is null)
            return new(0, 0);

        return spriteAssetReference switch
        {
            SpriteAssetReferenceFromBundleNamed namedReference =>
                ConvertSpriteReferenceFromCabNamed(namedReference),
            SpriteAssetReferenceFromBundleUnnamed unnamedReference =>
                ConvertSpriteReferenceFromCabUnnamedToPPtr(unnamedReference),
            SpriteAssetReferenceFromResources resourcesReference =>
                ConvertSpriteReferenceFromResourcesToPPtr(resourcesReference)
        };
    }

    private AssetPPtr ConvertSpriteReferenceFromCabNamed(SpriteAssetReferenceFromBundleNamed namedReference)
    {
        AssetsFileInstance fileInstance =
            GetAssetsFileInstanceFromBundlePath(namedReference.AssetBundlePath);
        List<long> pathIds = GetPathIdsFromNamedAssetInCab(fileInstance, namedReference.AssetPathInBundle);
        // If this is a sprite in an array, it means 0 is the Texture2D and 1 is index 0.
        int assetArrayIndex = namedReference.ArrayIndex is not null
            ? namedReference.ArrayIndex.Value + 1
            : 0;
        if (assetArrayIndex != 0 && assetArrayIndex >= pathIds.Count)
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The asset array index for the path {namedReference.AssetPathInBundle} is out of range as " +
                $"this array has {pathIds.Count - 1} assets while the array index is {namedReference.ArrayIndex!.Value}.");
        }

        // We need to reference the bundle if it had a sprite in it so we don't have to reserialize it in our bundle.
        if (!ExternalsFileIds.TryGetValue(fileInstance, out int fileId))
            fileId = AddExternalFileToBundle(fileInstance, true);

        return new()
        {
            FileId = fileId,
            PathId = pathIds[assetArrayIndex]
        };
    }

    private AssetPPtr ConvertSpriteReferenceFromCabUnnamedToPPtr(SpriteAssetReferenceFromBundleUnnamed unnamedReference)
    {
        // We need to reference the bundle if it had a sprite in it so we don't have to reserialize it in our bundle.
        if (!ExternalsFileIds.TryGetValue(unnamedReference.FileInstance, out int fileId))
            fileId = AddExternalFileToBundle(unnamedReference.FileInstance, true);
        return new()
        {
            FileId = fileId,
            PathId = unnamedReference.PathId
        };
    }

    private AssetPPtr ConvertSpriteReferenceFromResourcesToPPtr(SpriteAssetReferenceFromResources resourcesReference)
    {
        // A sprite in an array means that path 0 is the Texture2D and 1 is the sprite index 0.
        int resourcesArrayIndex = resourcesReference.ArrayIndex is not null
            ? resourcesReference.ArrayIndex.Value + 1
            : 0;
        if (!ResourcesPathIdByResourcesPath.TryGetValue(
                resourcesReference.ResourcesPath,
                out List<long> pathIds))
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"No such resources exists at {resourcesReference.ResourcesPath}");
        }

        if (resourcesArrayIndex != 0 && resourcesArrayIndex >= pathIds.Count)
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The resources array index for the path {resourcesReference.ResourcesPath} is out of range as " +
                $"this array has {pathIds.Count - 1} assets while the array index is {resourcesReference.ArrayIndex!.Value}.");
        }

        return new()
        {
            FileId = ExternalsFileIds[ResourcesAssetsFileInstance],
            PathId = pathIds[resourcesArrayIndex]
        };
    }

    private void SerializeClipToUnity(
        AssetTypeValueField newClip,
        EditableAnimationClip editableClip,
        HashSet<AssetPPtr> assetsDependencies)
    {
        // The name isn't important here, the state name is what matters, but the clip name can be anything.
        newClip["m_Name"].AsString = editableClip.Name;
        // This rule always matched the base game assets.
        newClip["m_HasGenericRootTransform"].AsBool = editableClip.Curves
            .Any(x => x.GameObjectPath == ""
                      && x is EditableAnimationTransformCurve transformCurve
                      && transformCurve.CurveType != TransformCurveType.Scale);
        AssetTypeValueField events = newClip["m_Events"]["Array"];
        foreach (EditableAnimationEvent animationEvent in editableClip.Events)
        {
            AssetTypeValueField newEvent = ValueBuilder.DefaultValueFieldFromArrayTemplate(events);
            animationEvent.SerializeToUnity(newEvent);
            events.Children.Add(newEvent);
        }

        // Curve bindings have to be laid out in a specific order where all the streamed ones appears first followed by
        // the constant ones. This binding indexation scheme also includes dimensions.
        List<EditableAnimationCurve> constantCurves = editableClip.FilteredCurves.Value
            .Where(x => x.IsConstantCurve.Value)
            .ToList();
        List<EditableAnimationCurve> nonConstantCurves = editableClip.FilteredCurves.Value
            .Where(x => !x.IsConstantCurve.Value)
            .ToList();
        List<EditableAnimationCurve> orderedCurves =
        [
            .. nonConstantCurves,
            .. constantCurves
        ];
        List<EditableAnimationCurve> nonConstantCurvesWithDimensions = [];
        foreach (EditableAnimationCurve animationCurve in nonConstantCurves)
        {
            nonConstantCurvesWithDimensions.Add(animationCurve);
            // A Transform curve is 3 dimensions so the same curve actually takes 3 binding indexes. Note that due to this
            // assumption, it means Quaternion curves aren't supported, but they are less convenient to use.
            if (animationCurve is EditableAnimationTransformCurve)
            {
                nonConstantCurvesWithDimensions.Add(animationCurve);
                nonConstantCurvesWithDimensions.Add(animationCurve);
            }
        }

        AssetTypeValueField clipBindingData = newClip["m_ClipBindingConstant"];
        AssetTypeValueField curveBindings = clipBindingData["genericBindings"]["Array"];
        foreach (EditableAnimationCurve animationCurve in orderedCurves)
        {
            AssetTypeValueField newBinding = ValueBuilder.DefaultValueFieldFromArrayTemplate(curveBindings);
            animationCurve.SerializeBindingToUnity(newBinding, _monoScriptCache, assetsDependencies);
            curveBindings.Children.Add(newBinding);
        }

        // We need to collect the PPtrs used so we can build the mapping later. The PPtr mappings maps integer values
        // to PPtrs and all curves share this mapping with duplicate PPtr appearing as their own entry. In the keyframes,
        // the float converted value will be used.
        List<AssetPPtr> pPtrs = [];
        SortedList<float, List<StreamedCurveKey>> streamedFrames = [];
        for (int i = 0; i < nonConstantCurvesWithDimensions.Count; i++)
        {
            EditableAnimationCurve curve = nonConstantCurvesWithDimensions[i];
            curve.AddKeyFramesToStreamedCurveKey(i, streamedFrames, pPtrs, ConvertSpriteAssetReferenceToPPtr);
            if (curve is EditableAnimationTransformCurve)
                i += 2;
        }

        AssetTypeValueField muscleClip = newClip["m_MuscleClip"];
        AssetTypeValueField clipDataInMuscleClip = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipDataInMuscleClip["m_StreamedClip"];
        streamedClip["curveCount"].AsUInt = streamedFrames.Count > 0
            ? (uint)streamedFrames.Max(x => x.Value.Count)
            : 0;

        bool hasAnyCurveData = orderedCurves.Count > 0;
        bool onlyConstants = hasAnyCurveData && orderedCurves.All(x => x.IsConstantCurve.Value);
        List<uint> rawStream = BuildClipStreamData(streamedFrames, nonConstantCurvesWithDimensions);
        // Every clip with curve data has a dummy +Infinity frame.
        if (hasAnyCurveData)
        {
            rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(float.PositiveInfinity), 0));
            rawStream.Add(0);
        }

        FillGeneralClipInfo(
            editableClip,
            muscleClip,
            clipDataInMuscleClip,
            hasAnyCurveData,
            onlyConstants,
            nonConstantCurves);

        AssetTypeValueField streamData = streamedClip["data"]["Array"];
        foreach (uint streamInt in rawStream)
        {
            AssetTypeValueField newInt = ValueBuilder.DefaultValueFieldFromArrayTemplate(streamData);
            newInt.AsUInt = streamInt;
            streamData.Children.Add(newInt);
        }

        AssetTypeValueField constants = clipDataInMuscleClip["m_ConstantClip"]["data"]["Array"];
        foreach (EditableAnimationCurve curve in constantCurves)
            curve.FillConstants(constants, pPtrs, ConvertSpriteAssetReferenceToPPtr);

        AssetTypeValueField valueDeltas = muscleClip["m_ValueArrayDelta"]["Array"];
        foreach (EditableAnimationCurve curve in orderedCurves)
            curve.FillValueDeltas(valueDeltas);

        AssetTypeValueField pPtrMapping = clipBindingData["pptrCurveMapping"]["Array"];
        foreach (AssetPPtr pPtr in pPtrs)
        {
            AssetTypeValueField newPPtr = ValueBuilder.DefaultValueFieldFromArrayTemplate(pPtrMapping);
            newPPtr["m_FileID"].AsInt = pPtr.FileId;
            newPPtr["m_PathID"].AsLong = pPtr.PathId;
            pPtrMapping.Children.Add(newPPtr);
            assetsDependencies.Add(pPtr);
        }

        newClip["m_MuscleClipSize"].AsUInt = streamData.Children.Count == 0
            ? 0
            : (uint)(MuscleClipBaseSize + rawStream.Count * sizeof(uint)
                                        + sizeof(float) * constants.Children.Count
                                        + sizeof(float) * 2 * valueDeltas.Children.Count);
    }

    /*
     * The format for each keyframe:
     * - Time in seconds, float
     * - Curve count in this keyframe, uint
     * Followed by for each curve in the keyframe:
     * - Binding index (takes into account dimensions), uint
     * - Coefficient X, float
     * - Coefficient Y, float
     * - Coefficient Z, float
     * - Value, float
     */
    private static List<uint> BuildClipStreamData(
        SortedList<float, List<StreamedCurveKey>> streamedFrames,
        List<EditableAnimationCurve> nonConstantCurvesWithDimensions)
    {
        List<uint> rawStream = [];
        if (streamedFrames.TryGetValue(0, out List<StreamedCurveKey>? firstFrameCurveKeys))
        {
            // All clips with values in the first frame have a float.MinValue keyframe.
            rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(float.MinValue), 0));
            rawStream.Add((uint)firstFrameCurveKeys.Count);
            foreach (StreamedCurveKey key in firstFrameCurveKeys)
            {
                rawStream.Add(key.BindingIndex);
                rawStream.Add(0);
                rawStream.Add(0);
                rawStream.Add(0);
                rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(key.Value), 0));
            }

            // We already put their values so we don't want to reprocess them.
            firstFrameCurveKeys.RemoveAll(x =>
                nonConstantCurvesWithDimensions[(int)x.BindingIndex] is EditableAnimationSpriteCurve);
            // This is a sorted list so the first one is the first frame.
            if (firstFrameCurveKeys.Count == 0)
                streamedFrames.Remove(0);
        }

        IList<float> orderedFrameTimes = streamedFrames.Keys;
        for (int i = 0; i < orderedFrameTimes.Count; i++)
        {
            List<uint> rawKeyFrame = [];
            float frameTime = orderedFrameTimes[i];
            rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(frameTime), 0));
            List<StreamedCurveKey> curveKeys = streamedFrames[frameTime];
            rawKeyFrame.Add((uint)curveKeys.Count);
            foreach (StreamedCurveKey curveKey in curveKeys)
            {
                rawKeyFrame.Add(curveKey.BindingIndex);
                float? nextFrameTime = null;
                StreamedCurveKey? nextFrameCurve = null;
                bool isCurvePPtr =
                    nonConstantCurvesWithDimensions[(int)curveKey.BindingIndex] is EditableAnimationSpriteCurve;

                // ReSharper disable once CompareOfFloatsByEqualityOperator
                if (curveKey.OutSlope != float.PositiveInfinity && !isCurvePPtr)
                {
                    for (int j = i + 1; j < orderedFrameTimes.Count; j++)
                    {
                        float time = orderedFrameTimes[j];
                        List<StreamedCurveKey> streamedCurveKeys = streamedFrames[time];
                        StreamedCurveKey? foundCurveKey =
                            streamedCurveKeys.SingleOrDefault(x => x.BindingIndex == curveKey.BindingIndex);
                        if (foundCurveKey is null)
                            continue;
                        nextFrameTime = time;
                        nextFrameCurve = foundCurveKey;
                        break;
                    }
                }

                if (nextFrameTime is not null && nextFrameCurve is not null)
                {
                    /*
                     * The formula for calculating the coefficients from the slope values are the following
                     * (provided by facs01 who implemented the reverse in AssetRipper)
                     *
                     * let dX = Delta of time between the next keyframe and the current one
                     * let dY = Delta of value between the next keyframe and the current one
                     * let iTn = The int tangent (slope) of the next keyframe
                     * let oT = The out tangent (slope) of the current keyframe
                     * let CoeffX = The x coefficient of the current keyframe
                     * let CoeffY = The y coefficient of the current keyframe
                     * let CoeffZ = The z coefficient of the current keyframe
                     *
                     * CoeffX = -2dY + dX(oT + iTn)
                     *         --------------------
                     *                 dX^3
                     *
                     * CoeffY = 3dY - dX(2oT + iTn)
                     *         --------------------
                     *                 dX^2
                     *
                     * CoeffZ = oT
                     *
                     * NOTE: There is some rounding errors meaning the values serialized won't be the exact same than the
                     * originals, but they will be very close, enough to not matter much.
                     */
                    // Checked with Ghidra, this is how Unity prevents a division by 0.
                    float dx = Math.Max(0.0001f, nextFrameTime.Value - frameTime);
                    float dy = nextFrameCurve.Value - curveKey.Value;
                    float nextInSlope = nextFrameCurve.InSlope;
                    float coefficientX = (-2 * dy + dx * (curveKey.OutSlope + nextInSlope))
                                         / (dx * dx * dx);
                    float coefficientY = (3 * dy - dx * (2 * curveKey.OutSlope + nextInSlope))
                                         / (dx * dx);
                    rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientX), 0));
                    rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientY), 0));
                }
                else
                {
                    rawKeyFrame.Add(0);
                    rawKeyFrame.Add(0);
                }

                // An out slope of +Infinity overrides the curve to be discontinuous of the next value so it has zero
                // coefficients.
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                float coefficientZ = curveKey.OutSlope == double.PositiveInfinity
                    ? 0
                    : curveKey.OutSlope;
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientZ), 0));
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(curveKey.Value), 0));
            }

            rawStream.AddRange(rawKeyFrame);
        }

        return rawStream;
    }

    private static void FillGeneralClipInfo(
        EditableAnimationClip editableClip,
        AssetTypeValueField muscleClip,
        AssetTypeValueField clipDataInMuscleClip,
        bool hasAnyCurveData,
        bool onlyConstants,
        List<EditableAnimationCurve> nonConstantCurves)
    {
        float stopTime;
        int frameCount;
        float minFrameTime;
        if (!hasAnyCurveData)
        {
            stopTime = 1f;
            frameCount = 0;
            minFrameTime = 0f;
        }
        else if (onlyConstants)
        {
            stopTime = 0f;
            frameCount = 2;
            minFrameTime = 0f;
        }
        else
        {
            int maxFrameNumber = nonConstantCurves.Max(x => x.KeyFrames.FrameNumbers[^1]);
            float maxFrameTime = maxFrameNumber / 60f;
            minFrameTime = nonConstantCurves.Min(x => x.KeyFrames.FrameNumbers[0]) / 60f;

            stopTime = maxFrameTime;
            // A PPtr curve causes an extra frame to appear.
            bool lastFrameHasPPtrCurve = nonConstantCurves
                .OfType<EditableAnimationSpriteCurve>()
                .Any(x => x.KeyFramesWithValues.ContainsKey(maxFrameNumber));
            if (lastFrameHasPPtrCurve)
                stopTime += 1f / 60f;
            // This is close, but not quite the same that Unity does (checked via Ghidra), Unity adds 0.99999994f instead.
            // however, it appears Mono rounds differently and this number ended up more accurate. It can still be off by
            // one, but because this is the dense frame count, it potentially doesn't matter as much.
            float frameCountFloat = stopTime * 60f + 0.999999994f;
            // The count is never 1, and it can only be 0 if there's no curves.
            frameCount = Math.Max(2, (int)frameCountFloat + 1);
        }

        muscleClip["m_StopTime"].AsFloat = stopTime;
        AssetTypeValueField averageSpeed = muscleClip["m_AverageSpeed"];
        averageSpeed[0].AsFloat = stopTime == 0 ? float.NaN : 0;
        averageSpeed[1].AsFloat = stopTime == 0 ? float.NaN : 0;
        averageSpeed[2].AsFloat = stopTime == 0 ? float.NaN : 0;
        muscleClip["m_AverageAngularSpeed"].AsFloat = stopTime == 0 ? float.NaN : 0;
        muscleClip["m_LoopTime"].AsBool = hasAnyCurveData && editableClip.PlayOnLoop;

        AssetTypeValueField denseClip = clipDataInMuscleClip["m_DenseClip"];
        denseClip["m_FrameCount"].AsInt = frameCount;
        denseClip["m_SampleRate"].AsFloat = hasAnyCurveData ? 60f : 0f;
        denseClip["m_BeginTime"].AsFloat = minFrameTime;
    }
}