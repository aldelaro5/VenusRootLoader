using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;
using VenusRootLoader.Api.Unity.AnimatorController;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;
using VenusRootLoader.Api.Unity.AssetReference;

namespace VenusRootLoader.Unity.SerializedAssets;

// This partial part handles anything related to assets deserialization logic.
internal sealed partial class SerializedAssetsManager
{
    // A representation of a streamed curve key frame for deserialization.
    internal sealed class SerializedStreamedFrame
    {
        internal required float Time { get; set; }
        internal List<SerializedCurveKey> Curves { get; } = [];
    }

    // A representation of a curve data inside a streamed key frame (with coefficients and matching slopes values).
    internal sealed class SerializedCurveKey
    {
        internal required uint BindingIndex { get; init; }
        internal required float CoefficientX { get; init; }
        internal required float CoefficientY { get; init; }
        internal required float CoefficientZ { get; init; }
        internal float InSlope { get; set; }
        internal float OutSlope { get; set; }
        internal required float Value { get; init; }
    }

    public AnimIdController ReadAnimIdControllerFromSerialized(
        AssetsFileInstance fileInstance,
        long controllerPathId)
    {
        AssetFileInfo assetFile = fileInstance.file.GetAssetInfo(controllerPathId);
        if (assetFile.TypeId != (int)AssetClassID.AnimatorController)
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"This asset in the bundle at {fileInstance.parentBundle.path} is not an animator controller.");
        }

        AssetTypeValueField controllerBaseField = AssetsManager.GetBaseField(fileInstance, assetFile);

        long pathId = ReserveNewPathIdForBundle(fileInstance, controllerPathId);
        AnimIdController animIdController = new() { PathIdInBundle = pathId };

        // The TOS is a cache of all CRC32 in the controller with their matching string. We need to parse it because it
        // allows easy recovery of all strings in the controller without having our own cache.
        Dictionary<uint, string> tosEntries = new();
        AssetTypeValueField tos = controllerBaseField["m_TOS"]["Array"];
        foreach (AssetTypeValueField stringEntry in tos)
            tosEntries.Add(stringEntry["first"].AsUInt, stringEntry["second"].AsString);

        AssetTypeValueField controller = controllerBaseField["m_Controller"];
        AssetTypeValueField parameters = controller["m_Values"]["data"]["m_ValueArray"]["Array"];
        AssetTypeValueField parametersDefaultValues = controller["m_DefaultValues"]["data"];
        Dictionary<uint, AnimatorParameter> parametersByCrc32 = [];
        foreach (AssetTypeValueField parameter in parameters)
        {
            AnimatorParameter newParameter = AnimatorParameter.ReadFromSerialized(
                parameter,
                parametersDefaultValues,
                out uint crc32ParameterName);
            string parameterName = tosEntries[crc32ParameterName];
            animIdController.Parameters.Add(parameterName, newParameter);
            parametersByCrc32.Add(crc32ParameterName, newParameter);
        }

        List<EditableAnimationClip> clipsInController = [];
        foreach (AssetTypeValueField clipInController in controllerBaseField["m_AnimationClips"]["Array"])
        {
            AssetPPtr clipPPtr = AssetPPtr.FromField(clipInController);
            if (clipPPtr.FileId != 0)
            {
                ThrowHelper.ThrowInvalidOperationException(
                    "This controller has an animation clip that belongs in a different assets file which is not supported.");
            }

            EditableAnimationClip newEditableClip = ReadClipFromSerialized(
                fileInstance,
                clipPPtr.PathId);
            clipsInController.Add(newEditableClip);
        }

        Dictionary<int, AnimatorState> statesByIndexes = [];
        AssetTypeValueField states =
            controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField stateData = states.Children[i]["data"];
            AnimatorState state =
                AnimatorState.ReadFromSerialized(stateData, clipsInController);
            string stateName = tosEntries[stateData["m_NameID"].AsUInt];
            animIdController.Animstates.Add(stateName, state);
            statesByIndexes.Add(i, state);
        }

        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField transitions = states.Children[i]["data"]["m_TransitionConstantArray"]["Array"];
            foreach (AssetTypeValueField transition in transitions)
            {
                AnimatorState state = statesByIndexes[i];
                AnimatorTransition newTransition = AnimatorTransition.ReadFromSerialized(
                    transition,
                    statesByIndexes,
                    parametersByCrc32);
                state.Transitions.Add(newTransition);
            }
        }

        return animIdController;
    }

    // The reservation scheme preserves any ressources.assets's path id so they can easily be compared, but anything custom
    // will end up starting at the max path id + 1 and increment each time.
    private long ReserveNewPathIdForBundle(AssetsFileInstance fileInstance, long originalPathId)
    {
        bool isFromResources = fileInstance.name == ResourcesAssetsFileName;
        if (isFromResources)
        {
            if (_nextPathId <= originalPathId)
                _nextPathId = originalPathId + 1;
            return originalPathId;
        }

        long pathId = _nextPathId;
        _nextPathId++;
        return pathId;
    }

    public EditableAnimationClip ReadClipFromSerialized(AssetsFileInstance fileInstance, long clipPathId)
    {
        AssetFileInfo assetFile = fileInstance.file.GetAssetInfo(clipPathId);
        if (assetFile.TypeId != (int)AssetClassID.AnimationClip)
        {
            ThrowHelper.ThrowArgumentException(
                $"This asset in the bundle at {fileInstance.parentBundle.path} is not an animation clip.");
        }

        AssetFileInfo clipAsset = fileInstance.file.GetAssetInfo(clipPathId);
        AssetTypeValueField clip = AssetsManager.GetBaseField(fileInstance, clipAsset);
        long pathId = ReserveNewPathIdForBundle(fileInstance, clipPathId);
        EditableAnimationClip editableClip = new(clip["m_Name"].AsString) { PathIdInBundle = pathId };

        AssetTypeValueField muscleClip = clip["m_MuscleClip"];
        editableClip.PlayOnLoop = muscleClip["m_LoopTime"].AsBool;
        foreach (AssetTypeValueField animationEvent in clip["m_Events"]["Array"])
        {
            EditableAnimationEvent newAnimationEvent = EditableAnimationEvent.ReadFromSerialized(animationEvent);
            editableClip.Events.Add(newAnimationEvent);
        }

        AssetTypeValueField clipBindingData = clip["m_ClipBindingConstant"];
        foreach (AssetTypeValueField curveBinding in clipBindingData["genericBindings"]["Array"])
        {
            EditableAnimationCurve editableCurve = EditableAnimationCurve.ReadCurveFromSerialized(
                AssetsManager,
                GlobalManagersAssetsFileInstance,
                curveBinding,
                Crc32Cache);
            editableClip.Curves.Add(editableCurve);
        }

        List<EditableAnimationCurve> curvesWithDimension = [];
        foreach (EditableAnimationCurve curve in editableClip.Curves)
        {
            curvesWithDimension.Add(curve);
            // A Transform curve is 3 dimensions so the same curve actually takes 3 binding indexes. Note that due to this
            // assumption, it means Quaternion curves aren't supported, but they are less convenient to use.
            if (curve is not EditableAnimationTransformCurve)
                continue;
            curvesWithDimension.Add(curve);
            curvesWithDimension.Add(curve);
        }

        // PPtr curves are done using integers that are then converted to float. Each integer maps to a specific PPtr in
        // the clip. This mapping is shared, but duplicate PPtr still gets their own entry in the mapping.
        List<AssetPPtr> pPtrMapping = [];
        foreach (AssetTypeValueField pPtr in clipBindingData["pptrCurveMapping"]["Array"])
            pPtrMapping.Add(AssetPPtr.FromField(pPtr));

        AssetTypeValueField clipData = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        AssetTypeValueField streamedDataArray = streamedClip["data"]["Array"];
        List<SerializedStreamedFrame> frames = GetFramesInClip(streamedDataArray);
        ProcessStreamedFrames(fileInstance, frames, curvesWithDimension, pPtrMapping);
        ProcessConstants(muscleClip, streamedClip, clipData, frames, curvesWithDimension);

        return editableClip;
    }

    private static List<SerializedStreamedFrame> GetFramesInClip(AssetTypeValueField streamedDataArray)
    {
        List<SerializedStreamedFrame> frames = [];
        for (int i = 0; i < streamedDataArray.Children.Count; i++)
        {
            float time = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
            i++;

            uint curveCount = streamedDataArray[i].AsUInt;
            SerializedStreamedFrame frame = new() { Time = time };
            for (int j = 0; j < curveCount; j++)
            {
                i++;
                uint bindingIndex = streamedDataArray[i].AsUInt;
                i++;
                float coefficientX = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float coefficientY = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float coefficientZ = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float value = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);

                SerializedCurveKey curveKey = new()
                {
                    BindingIndex = bindingIndex,
                    CoefficientX = coefficientX,
                    CoefficientY = coefficientY,
                    CoefficientZ = coefficientZ,
                    Value = value
                };
                frame.Curves.Add(curveKey);
            }

            frames.Add(frame);
        }

        return frames;
    }

    private void ProcessStreamedFrames(
        AssetsFileInstance fileWithClip,
        List<SerializedStreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension,
        List<AssetPPtr> pPtrMapping)
    {
        // First frame is float.MinValue so it needs fixing
        if (frames.Count > 1)
            frames[0].Time = 0;
        // Last frame is dummy +Infinity
        int actualFrameCount = frames.Count - 1;
        for (int i = 0; i < actualFrameCount; i++)
        {
            SerializedStreamedFrame frame = frames[i];
            bool isLastFrame = i == actualFrameCount - 1;
            for (int j = 0; j < frame.Curves.Count; j++)
            {
                SerializedCurveKey curveKey = frame.Curves[j];
                EditableAnimationCurve bindingWithDimension = curvesWithDimension[(int)curveKey.BindingIndex];
                switch (bindingWithDimension)
                {
                    case EditableAnimationFieldBoundCurve fieldBoundCurve:
                        {
                            if (i == 0)
                                continue;
                            SerializedCurveKey curve = frame.Curves[j];
                            if (!isLastFrame && TryGetNextFrame(
                                    frames,
                                    i,
                                    curveKey.BindingIndex,
                                    out SerializedStreamedFrame? nextFrame,
                                    out int nextCurveIndex))
                            {
                                SerializedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                                CalculateSlopes(frame.Time, nextFrame.Time, curve, nextCurve);
                            }

                            KeyFrameFloat newKeyFrame = new(
                                curve.InSlope,
                                curve.OutSlope,
                                curveKey.Value);
                            fieldBoundCurve.KeyFramesWithValues[(int)Math.Round(frame.Time * 60f)] = newKeyFrame;
                            break;
                        }
                    case EditableAnimationTransformCurve transformCurve:
                        {
                            if (i == 0)
                            {
                                j += 2;
                                continue;
                            }

                            List<float> inSlopes = [0, 0, 0];
                            List<float> outSlopes = [0, 0, 0];
                            List<float> values = [0, 0, 0];
                            for (int k = 0; k < 3; k++)
                            {
                                SerializedCurveKey curve = frame.Curves[j + k];
                                if (!isLastFrame && TryGetNextFrame(
                                        frames,
                                        i,
                                        curve.BindingIndex,
                                        out SerializedStreamedFrame? nextFrame,
                                        out int nextCurveIndex))
                                {
                                    SerializedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                                    CalculateSlopes(frame.Time, nextFrame.Time, curve, nextCurve);
                                }

                                inSlopes[k] = curve.InSlope;
                                outSlopes[k] = curve.OutSlope;
                                values[k] = curve.Value;
                            }

                            // Transform curves have 3 dimensions so they appear thrice in a row.
                            j += 2;

                            KeyFrameVector3 keyFrame = new(
                                new(inSlopes[0], inSlopes[1], inSlopes[2]),
                                new(outSlopes[0], outSlopes[1], outSlopes[2]),
                                new(values[0], values[1], values[2]));
                            transformCurve.KeyFramesWithValues[(int)Math.Round(frame.Time * 60f)] = keyFrame;
                            break;
                        }
                    case EditableAnimationSpriteCurve spriteCurve:
                        {
                            AssetPPtr spritePPtr = pPtrMapping[(int)curveKey.Value];
                            SpriteAssetReference? assetLoader =
                                GetSpriteAssetReferenceFromPPtr(fileWithClip, spritePPtr);
                            KeyFrameSprite keyFrameSprite = new(assetLoader);
                            spriteCurve.KeyFramesWithValues[(int)Math.Round(frame.Time * 60f)] = keyFrameSprite;
                            break;
                        }
                }
            }
        }
    }

    private SpriteAssetReference? GetSpriteAssetReferenceFromPPtr(
        AssetsFileInstance fileWithClip,
        AssetPPtr spritePPtr)
    {
        if (spritePPtr.IsNull())
            return null;
        if (fileWithClip.name == ResourcesAssetsFileName)
            return GetSpriteResourcesReferenceFromPPtr(spritePPtr);

        if (spritePPtr.FileId != 0)
        {
            ThrowHelper.ThrowInvalidOperationException<AssetsFileInstance>(
                "There's a sprite inside an animation clip that belongs in a different assets file which is not supported.");
        }

        return new SpriteAssetReferenceFromBundleUnnamed(fileWithClip, spritePPtr.PathId);
    }

    private SpriteAssetReferenceFromResources GetSpriteResourcesReferenceFromPPtr(AssetPPtr spritePPtr)
    {
        string resourcesPath = ResourcesPathByPathId[spritePPtr.PathId];
        List<long> pathIdsOfPath = ResourcesPathIdByResourcesPath[resourcesPath];
        int indexOfPath = pathIdsOfPath.IndexOf(spritePPtr.PathId);
        // If there's an index, that means 0 is the main asset so index 0 is actually 1 in our mapping.
        SpriteAssetReferenceFromResources spriteReference = indexOfPath > 0
            ? new(resourcesPath, indexOfPath - 1)
            : new(resourcesPath);
        return spriteReference;
    }

    // Obtains the next keyframe with a matching curve.
    private static bool TryGetNextFrame(
        List<SerializedStreamedFrame> streamedFrames,
        int currentFrame,
        uint bindingIndex,
        [MaybeNullWhen(false)] out SerializedStreamedFrame nextFrame,
        out int nextCurveIndex)
    {
        for (int frameIndex = currentFrame + 1; frameIndex < streamedFrames.Count; frameIndex++)
        {
            nextFrame = streamedFrames[frameIndex];
            for (nextCurveIndex = 0; nextCurveIndex < nextFrame.Curves.Count; nextCurveIndex++)
            {
                SerializedCurveKey curve = nextFrame.Curves[nextCurveIndex];
                if (curve.BindingIndex == bindingIndex)
                {
                    return true;
                }
            }
        }

        nextFrame = null;
        nextCurveIndex = -1;
        return false;
    }

    /*
     * The formula for calculating slope values from cubic bezier coefficients are the following (inspired by AssetRipper):
     *
     * let dX = Delta of time between the next keyframe and the current one
     * let iTn = The in tangent (slope) of the next keyframe
     * let oT = The ou tangent (slope) of the current keyframe
     * let CoeffX = The x coefficient of the current keyframe
     * let CoeffY = The y coefficient of the current keyframe
     * let CoeffZ = The z coefficient of the current keyframe
     *
     * oT = CoeffZ
     * iTn = 3CoeffX * dX^2 + 2CoeffY * dX + CoeffZ
     */
    private static void CalculateSlopes(
        float time,
        float nextTime,
        SerializedCurveKey currentKey,
        SerializedCurveKey nextKey)
    {
        if (currentKey.CoefficientX != 0 ||
            currentKey.CoefficientY != 0 ||
            currentKey.CoefficientZ != 0)
        {
            float dx = nextTime - time;
            currentKey.OutSlope = currentKey.CoefficientZ;
            nextKey.InSlope = 3 * currentKey.CoefficientX * (dx * dx)
                              + 2 * currentKey.CoefficientY * dx
                              + currentKey.CoefficientZ;
        }
        else
        {
            // This is a special case where we know the value changes discontinuously to the next. +Inifnity forces Unity
            // to do this which is likely the intent if all slope values are 0.
            // ReSharper disable once CompareOfFloatsByEqualityOperator
            if (currentKey.Value != nextKey.Value)
                currentKey.OutSlope = float.PositiveInfinity;
        }
    }

    // This processes the constant curves which are curves that Unity optimized to be a simple value since it was determined
    // that the value of the curve never changes. This means they are encoded differently and needs to be processed separately.
    private static void ProcessConstants(
        AssetTypeValueField muscleClip,
        AssetTypeValueField streamedClip,
        AssetTypeValueField clipData,
        List<SerializedStreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension)
    {
        AssetTypeValueField constantsData = clipData["m_ConstantClip"]["data"]["Array"];
        if (constantsData.Children.Count == 0)
            return;

        int streamedCurveCount = (int)streamedClip["curveCount"].AsUInt;
        float stopTime = muscleClip["m_StopTime"].AsFloat;
        List<float> constants = [];
        foreach (AssetTypeValueField data in constantsData)
            constants.Add(data.AsFloat);

        float lastFrameTime = GetLastConstantFrameTime(stopTime, frames, curvesWithDimension);
        for (int i = 0; i < constants.Count; i++)
        {
            EditableAnimationCurve bindingWithDimension = curvesWithDimension[i + streamedCurveCount];
            int frameCount = lastFrameTime == 0f ? 1 : 2;
            float frameTime = 0f;
            for (int j = 0; j < frameCount; j++)
            {
                switch (bindingWithDimension)
                {
                    case EditableAnimationFieldBoundCurve fieldBoundCurve:
                        {
                            float value = constants[i];
                            KeyFrameFloat newKeyFrame = new(
                                0,
                                0,
                                value);
                            fieldBoundCurve.KeyFramesWithValues.Add((int)Math.Round(frameTime * 60f), newKeyFrame);
                            break;
                        }
                    case EditableAnimationTransformCurve transformCurve:
                        {
                            KeyFrameVector3 keyFrame = new(
                                Vector3.zero,
                                Vector3.zero,
                                new(constants[i + 0], constants[i + 1], constants[i + 2]));
                            transformCurve.KeyFramesWithValues.Add((int)Math.Round(frameTime * 60f), keyFrame);
                            break;
                        }
                    case EditableAnimationSpriteCurve:
                        {
                            // PPtr curves seemingly can't be constants even when building a curve containing a single keyframe.
                            ThrowHelper.ThrowNotSupportedException();
                            break;
                        }
                }

                frameTime += lastFrameTime;
            }

            // Transform curves have 3 dimensions so they appear thrice in a row.
            if (bindingWithDimension is EditableAnimationTransformCurve)
                i += 2;
        }
    }

    // Adapted from AssetRipper and found to mostly match the base game.
    private static float GetLastConstantFrameTime(
        float stopTime,
        List<SerializedStreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension)
    {
        float lastFrameTime = stopTime;
        if (lastFrameTime == 0f || frames.Count <= 1)
            return lastFrameTime;

        int stopTimeIndex = (int)Math.Round(stopTime * 60);
        SerializedStreamedFrame lastStreamedFrame = frames[^2];
        int lastStreamedFrameIndex = lastStreamedFrame.Time > 0 ? (int)Math.Round(lastStreamedFrame.Time * 60) : 0;
        if (stopTimeIndex - lastStreamedFrameIndex != 1)
            return lastFrameTime;

        // Check if last StreamedFrame has a PPtrCurve, because it adds 1 extra frame to MuscleClip.StopTime
        foreach (SerializedCurveKey curveKey in lastStreamedFrame.Curves)
        {
            EditableAnimationCurve curve = curvesWithDimension[(int)curveKey.BindingIndex];
            if (curve is not EditableAnimationSpriteCurve)
                continue;
            lastFrameTime = lastStreamedFrame.Time > 0 ? lastStreamedFrame.Time : 0f;
            break;
        }

        return lastFrameTime;
    }
}