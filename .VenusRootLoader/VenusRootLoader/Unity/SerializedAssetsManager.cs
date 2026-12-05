using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions;
using UnityEngine;
using VenusRootLoader.Api;
using VenusRootLoader.Api.Unity.AnimationClip;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;
using VenusRootLoader.Api.Unity.AnimatorController;
using VenusRootLoader.Unity.AssetLoading;

namespace VenusRootLoader.Unity;

internal interface ISerializedAssetsManager
{
    AssetsManager AssetsManager { get; }
    AssetsFileInstance ResourcesAssetsFileInstance { get; }
    AssetsFileInstance GlobalManagersAssetsFileInstance { get; }
    Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; }
    Dictionary<long, string> ResourcesPathByPathId { get; }

    EditableAnimatorController ReadControllerFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId);

    EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId);
}

// TODO: UnloadAll when possible
internal sealed class SerializedAssetsManager : ISerializedAssetsManager
{
    internal sealed class SerializedStreamedFrame
    {
        internal required float Time { get; set; }
        internal List<SerializedCurveKey> Curves { get; } = [];
    }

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

    private readonly GameExecutionContext _gameExecutionContext;
    private readonly BudLoaderContext _budLoaderContext;
    private readonly IFileSystem _fileSystem;
    private readonly Crc32Cache _crc32Cache;

    public AssetsManager AssetsManager { get; } = new()
    {
        UseTemplateFieldCache = true,
        UseMonoTemplateFieldCache = true,
        UseRefTypeManagerCache = true,
        UseQuickLookup = true
    };

    public AssetsFileInstance ResourcesAssetsFileInstance { get; }
    public AssetsFileInstance GlobalManagersAssetsFileInstance { get; }

    public Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; } =
        new(StringComparer.InvariantCultureIgnoreCase);

    public Dictionary<long, string> ResourcesPathByPathId { get; } = [];

    public SerializedAssetsManager(
        GameExecutionContext gameExecutionContext,
        BudLoaderContext budLoaderContext,
        IFileSystem fileSystem,
        Crc32Cache crc32Cache)
    {
        _gameExecutionContext = gameExecutionContext;
        _budLoaderContext = budLoaderContext;
        _fileSystem = fileSystem;
        _crc32Cache = crc32Cache;

        string gameBundlePath = _fileSystem.Path.Combine(_gameExecutionContext.DataDir, "data.unity3d");
        string gameManagedDirectoryPath = _fileSystem.Path.Combine(_gameExecutionContext.DataDir, "Managed");
        string classDataTpkPath = _fileSystem.Path.Combine(_budLoaderContext.LoaderPath, "classdata.tpk");
        AssetsManager.LoadClassPackage(classDataTpkPath);

        BundleFileInstance bundleInstance = AssetsManager.LoadBundleFile(gameBundlePath);
        ResourcesAssetsFileInstance = AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "resources.assets");
        GlobalManagersAssetsFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers.assets");
        AssetsFileInstance globalManagersFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers");

        AssetsManager.LoadClassDatabaseFromPackage(globalManagersFileInstance.file.Metadata.UnityVersion);
        AssetsManager.MonoTempGenerator = new MonoCecilTempGenerator(gameManagedDirectoryPath);

        AssetFileInfo resourceManager =
            globalManagersFileInstance.file.GetAssetsOfType(AssetClassID.ResourceManager)[0];
        AssetTypeValueField resourceManagerBaseField =
            AssetsManager.GetBaseField(globalManagersFileInstance, resourceManager);
        AssetTypeValueField resourcesContainers = resourceManagerBaseField["m_Container.Array"];
        foreach (AssetTypeValueField resourceContainer in resourcesContainers)
        {
            string path = resourceContainer[0].AsString;
            AssetPPtr pPtr = AssetPPtr.FromField(resourceContainer[1]);
            if (ResourcesPathIdByResourcesPath.TryGetValue(path, out List<long> pathIds))
            {
                pathIds.Add(pPtr.PathId);
            }
            else
            {
                ResourcesPathIdByResourcesPath[path] = [pPtr.PathId];
            }

            ResourcesPathByPathId[pPtr.PathId] = path;
        }

        _crc32Cache.Init(AssetsManager, ResourcesAssetsFileInstance);
    }

    public EditableAnimatorController ReadControllerFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId)
    {
        AssetTypeValueField controllerBaseField = AssetsManager.GetBaseField(assetsFileInstance, controllerPathId);
        string name = controllerBaseField["m_Name"].AsString;
        EditableAnimatorController editableController = new(name) { OriginalPathId = controllerPathId };

        Dictionary<uint, string> tosEntries = new();
        AssetTypeValueField tos = controllerBaseField["m_TOS"]["Array"];
        foreach (AssetTypeValueField stringEntry in tos)
            tosEntries.Add(stringEntry["first"].AsUInt, stringEntry["second"].AsString);

        AssetTypeValueField controller = controllerBaseField["m_Controller"];
        AssetTypeValueField parameters = controller["m_Values"]["data"]["m_ValueArray"]["Array"];
        AssetTypeValueField parametersDefaultValues = controller["m_DefaultValues"]["data"];
        Dictionary<uint, EditableAnimatorParameter> parametersByCrc32 = [];
        foreach (AssetTypeValueField parameter in parameters)
        {
            EditableAnimatorParameter editableParameter = EditableAnimatorParameter.ReadFromSerialized(
                parameter,
                parametersDefaultValues,
                out uint crc32ParameterName);
            string parameterName = tosEntries[crc32ParameterName];
            editableController.Parameters.Add(parameterName, editableParameter);
            parametersByCrc32.Add(crc32ParameterName, editableParameter);
        }

        List<EditableAnimationClip> clipsInController = [];
        foreach (AssetTypeValueField clipInController in controllerBaseField["m_AnimationClips"]["Array"])
        {
            AssetPPtr clipPptr = AssetPPtr.FromField(clipInController);
            EditableAnimationClip newEditableClip = ReadClipFromSerialized(
                assetsFileInstance,
                clipPptr.PathId);
            clipsInController.Add(newEditableClip);
        }

        Dictionary<int, EditableAnimatorState> statesByIndexes = [];
        AssetTypeValueField states =
            controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField stateData = states.Children[i]["data"];
            EditableAnimatorState editableState =
                EditableAnimatorState.ReadFromSerialized(stateData, clipsInController);
            string stateName = tosEntries[stateData["m_NameID"].AsUInt];
            editableController.AnimationStates.Add(stateName, editableState);
            statesByIndexes.Add(i, editableState);
        }

        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField transitions = states.Children[i]["data"]["m_TransitionConstantArray"]["Array"];
            foreach (AssetTypeValueField transition in transitions)
            {
                EditableAnimatorState state = statesByIndexes[i];
                EditableAnimatorTransition editableTransition =
                    EditableAnimatorTransition.ReadFromSerialized(transition, statesByIndexes, parametersByCrc32);
                state.Transitions.Add(editableTransition);
            }
        }

        return editableController;
    }

    public EditableAnimationClip ReadClipFromSerialized(
        AssetsFileInstance assetsFileInstance,
        long controllerPathId)
    {
        AssetFileInfo clipAsset = assetsFileInstance.file.GetAssetInfo(controllerPathId);
        AssetTypeValueField clip = AssetsManager.GetBaseField(assetsFileInstance, clipAsset);
        EditableAnimationClip editableClip = new(clip["m_Name"].AsString) { OriginalPathId = controllerPathId };
        AssetTypeValueField muscleClip = clip["m_MuscleClip"];
        editableClip.Loop = muscleClip["m_LoopTime"].AsBool;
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
                _crc32Cache);
            editableClip.AnimationCurves.Add(editableCurve);
        }

        List<EditableAnimationCurve> curvesWithDimension = [];
        foreach (EditableAnimationCurve curve in editableClip.AnimationCurves)
        {
            curvesWithDimension.Add(curve);
            if (curve is not EditableAnimationTransformCurve)
                continue;
            curvesWithDimension.Add(curve);
            curvesWithDimension.Add(curve);
        }

        List<AssetPPtr> pPtrMapping = [];
        foreach (AssetTypeValueField pPtr in clipBindingData["pptrCurveMapping"]["Array"])
            pPtrMapping.Add(AssetPPtr.FromField(pPtr));

        AssetTypeValueField clipData = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        AssetTypeValueField streamedDataArray = streamedClip["data"]["Array"];
        List<SerializedStreamedFrame> frames = GetFramesInClip(streamedDataArray);
        ProcessStreamedFrames(frames, curvesWithDimension, pPtrMapping);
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

                            EditableAnimationKeyframeFloat newKeyFrame = new(
                                curve.InSlope,
                                curve.OutSlope,
                                curveKey.Value);
                            fieldBoundCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = newKeyFrame;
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

                            j += 2;

                            EditableAnimationKeyframeVector keyFrame = new(
                                new(inSlopes[0], inSlopes[1], inSlopes[2]),
                                new(outSlopes[0], outSlopes[1], outSlopes[2]),
                                new(values[0], values[1], values[2]));
                            transformCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = keyFrame;
                            break;
                        }
                    case EditableAnimationSpriteCurve spriteCurve:
                        {
                            AssetPPtr spritePPtr = pPtrMapping[(int)curveKey.Value];
                            AssetLoaderFromResources<Sprite>? assetLoader;
                            if (spritePPtr.IsNull())
                            {
                                assetLoader = null;
                            }
                            else
                            {
                                string resourcesPath = ResourcesPathByPathId[spritePPtr.PathId];
                                AssetTypeValueField sprite = AssetsManager.GetBaseField(
                                    ResourcesAssetsFileInstance,
                                    spritePPtr.PathId);
                                string name = sprite["m_Name"].AsString;
                                int lastUnderscore = name.LastIndexOf('_');
                                if (lastUnderscore > 0)
                                {
                                    int arrayIndex = int.Parse(name[(lastUnderscore + 1)..]);
                                    assetLoader = new(resourcesPath, arrayIndex);
                                }
                                else
                                {
                                    assetLoader = new(resourcesPath);
                                }
                            }

                            EditableAnimationKeyframeAsset keyframeAsset = new(assetLoader);
                            spriteCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = keyframeAsset;
                            break;
                        }
                }
            }
        }
    }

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
            // ReSharper disable once CompareOfFloatsByEqualityOperator
            if (currentKey.Value != nextKey.Value)
                currentKey.OutSlope = float.PositiveInfinity;
        }
    }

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
                            EditableAnimationKeyframeFloat newKeyFrame = new(
                                0,
                                0,
                                value);
                            fieldBoundCurve.KeyFrames.Add((int)Math.Round(frameTime * 60f), newKeyFrame);
                            break;
                        }
                    case EditableAnimationTransformCurve transformCurve:
                        {
                            EditableAnimationKeyframeVector keyFrame = new(
                                Vector3.zero,
                                Vector3.zero,
                                new(constants[i + 0], constants[i + 1], constants[i + 2]));
                            transformCurve.KeyFrames.Add((int)Math.Round(frameTime * 60f), keyFrame);
                            break;
                        }
                    case EditableAnimationSpriteCurve:
                        {
                            ThrowHelper.ThrowNotSupportedException();
                            break;
                        }
                }

                frameTime += lastFrameTime;
            }

            if (bindingWithDimension is EditableAnimationTransformCurve)
                i += 2;
        }
    }

    private static float GetLastConstantFrameTime(
        float stopTime,
        List<SerializedStreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension)
    {
        float lastFrameTime = stopTime;
        if (lastFrameTime != 0f && frames.Count > 1)
        {
            int stopTimeIndex = (int)Math.Round(stopTime * 60);
            SerializedStreamedFrame lastStreamedFrame = frames[^2];
            int lastStreamedFrameIndex = lastStreamedFrame.Time > 0 ? (int)Math.Round(lastStreamedFrame.Time * 60) : 0;
            if (stopTimeIndex - lastStreamedFrameIndex == 1)
            {
                // check if last StreamedFrame has a PPtrCurve, because it adds 1 extra frame to MuscleClip.StopTime
                foreach (SerializedCurveKey curveKey in lastStreamedFrame.Curves)
                {
                    EditableAnimationCurve curve = curvesWithDimension[(int)curveKey.BindingIndex];
                    if (curve is not EditableAnimationSpriteCurve)
                        continue;
                    lastFrameTime = lastStreamedFrame.Time > 0 ? lastStreamedFrame.Time : 0f;
                    break;
                }
            }
        }

        return lastFrameTime;
    }
}