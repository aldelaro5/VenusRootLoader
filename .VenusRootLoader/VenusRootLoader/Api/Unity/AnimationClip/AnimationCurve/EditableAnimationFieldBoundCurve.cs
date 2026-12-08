using AssetsTools.NET;
using AssetsTools.NET.Extra;
using UnityEngine;
using VenusRootLoader.Unity.SerializedAssets;
using VenusRootLoader.Utility;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

public enum FieldCurveBindingType
{
    GameObject,
    MeshCollider,
    MidPos,
    SpriteBounce,
    SpriteRenderer
}

public sealed class EditableAnimationFieldBoundCurve : EditableAnimationCurve
{
    public string FieldName { get; set; }
    public FieldCurveBindingType CurveType { get; set; }
    public SortedList<int, EditableAnimationKeyframeFloat> KeyFrames { get; } = [];

    public EditableAnimationFieldBoundCurve(
        string gameObjectPath,
        string fieldName,
        FieldCurveBindingType curveType) : base(gameObjectPath)
    {
        FieldName = fieldName;
        CurveType = curveType;
    }

    internal override IList<int> GetKeyFrameTimes() => KeyFrames.Keys;

    internal override Lazy<bool> IsConstantCurve => new(() => KeyFrames.Values.All(x =>
        x.Value == KeyFrames.Values[0].Value &&
        x is { InSlope: 0, OutSlope: 0 or float.PositiveInfinity }));

    internal override void FillConstants(
        AssetTypeValueField constantsArray,
        List<AssetPPtr> pPtrMapping,
        Func<IAssetLoader<Sprite>?, AssetPPtr> convertAssetLoaderToPPtr)
    {
        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
        newConstant.AsFloat = KeyFrames.Values[0].Value;
        constantsArray.Children.Add(newConstant);
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
        float start = KeyFrames.Values[0].Value;
        float stop = KeyFrames.Values[^1].Value;
        bool isConstant = IsConstantCurve.Value;
        newValueDelta["m_Start"].AsFloat = isConstant
            ? start
            : start == (float)-0.0
                ? 0
                : start;
        newValueDelta["m_Stop"].AsFloat = isConstant
            ? stop
            : stop == (float)-0.0
                ? 0
                : stop;
        valueDeltasArray.Children.Add(newValueDelta);
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        IDictionary<float, List<SerializedAssetsManager.StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping,
        Func<IAssetLoader<Sprite>?, AssetPPtr> convertAssetLoaderToPPtr)
    {
        foreach (KeyValuePair<int, EditableAnimationKeyframeFloat> keyframeFloat in KeyFrames)
        {
            float timeInSeconds = keyframeFloat.Key / 60f;
            if (!streamedFrames.TryGetValue(
                    timeInSeconds,
                    out List<SerializedAssetsManager.StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }

            keyframeFloat.Value.AddDataToStreamedFrames(baseBindingIndex, keyFrames);
        }
    }

    internal override void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        MonoScriptCache monoScriptCache,
        HashSet<AssetPPtr> assetsDependencies)
    {
        base.SerializeBindingToUnity(newBinding, monoScriptCache, assetsDependencies);
        newBinding["attribute"].AsUInt = Crc32Algorithm.HashUtf8(FieldName);
        AssetTypeValueField script = newBinding["script"];
        switch (CurveType)
        {
            case FieldCurveBindingType.GameObject:
            case FieldCurveBindingType.SpriteRenderer:
            case FieldCurveBindingType.MeshCollider:
                {
                    script["m_FileID"].AsInt = 0;
                    script["m_PathID"].AsLong = 0;
                    break;
                }
            case FieldCurveBindingType.MidPos:
                {
                    long midPosPathId = monoScriptCache.ScriptNamesToPathId[nameof(FieldCurveBindingType.MidPos)];
                    AssetPPtr scriptPPtr = new(2, midPosPathId);
                    script["m_FileID"].AsInt = scriptPPtr.FileId;
                    script["m_PathID"].AsLong = scriptPPtr.PathId;
                    assetsDependencies.Add(scriptPPtr);
                    break;
                }
            case FieldCurveBindingType.SpriteBounce:
                {
                    long spriteBouncePathId =
                        monoScriptCache.ScriptNamesToPathId[nameof(FieldCurveBindingType.SpriteBounce)];
                    AssetPPtr scriptPPtr = new(2, spriteBouncePathId);
                    script["m_FileID"].AsInt = scriptPPtr.FileId;
                    script["m_PathID"].AsLong = scriptPPtr.PathId;
                    assetsDependencies.Add(scriptPPtr);
                    break;
                }
            default:
                throw new ArgumentOutOfRangeException();
        }

        newBinding["typeID"].AsInt = CurveType switch
        {
            FieldCurveBindingType.GameObject => (int)AssetClassID.GameObject,
            FieldCurveBindingType.MeshCollider => (int)AssetClassID.MeshCollider,
            FieldCurveBindingType.MidPos => (int)AssetClassID.MonoBehaviour,
            FieldCurveBindingType.SpriteBounce => (int)AssetClassID.MonoBehaviour,
            FieldCurveBindingType.SpriteRenderer => (int)AssetClassID.SpriteRenderer,
            _ => throw new ArgumentOutOfRangeException()
        };
        newBinding["customType"].AsByte = 0;
        newBinding["isPPtrCurve"].AsBool = false;
    }

    internal static EditableAnimationFieldBoundCurve GetScriptCurve(
        AssetTypeValueField curveBinding,
        string gameObjectPath,
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance,
        Crc32Cache crc32Cache)
    {
        AssetPPtr scriptPPtr = AssetPPtr.FromField(curveBinding["script"]);
        AssetFileInfo scriptFile = globalManagerAssetsFileInstance.file.GetAssetInfo(scriptPPtr.PathId);
        AssetTypeValueField script = assetsManager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
        string name = script["m_Name"].AsString;
        FieldCurveBindingType curveBindingType = (FieldCurveBindingType)Enum.Parse(typeof(FieldCurveBindingType), name);
        string fieldName = curveBindingType switch
        {
            FieldCurveBindingType.SpriteBounce => crc32Cache.SpriteBounceFieldsByCrc32
                [curveBinding["attribute"].AsUInt],
            FieldCurveBindingType.MidPos => crc32Cache.MidPosFieldsByCrc32[curveBinding["attribute"].AsUInt],
            _ => throw new ArgumentOutOfRangeException()
        };
        return new EditableAnimationFieldBoundCurve(gameObjectPath, fieldName, curveBindingType);
    }
}