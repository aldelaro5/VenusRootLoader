using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

public sealed class EditableAnimationSpriteCurve : EditableAnimationCurve
{
    public override IKeyFrameCollection KeyFrames => KeyFramesWithValues;
    public KeyFrameWithValueCollection KeyFramesWithValues { get; } = [];
    public EditableAnimationSpriteCurve(string path) : base(path) { }

    internal override IList<int> GetKeyFrameTimes() => KeyFramesWithValues.FrameNumbers;

    internal override Lazy<bool> IsConstantCurve => new(() => false);

    internal override void FillConstants(
        AssetTypeValueField constantsArray,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr)
    {
        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
        newConstant.AsFloat = pPtrMapping.Count;
        pPtrMapping.Add(convertSpriteReferenceToPPtr(KeyFramesWithValues.Values[0].Value));
        constantsArray.Children.Add(newConstant);
        foreach (KeyFrameSprite keyFrame in KeyFramesWithValues.Values)
            keyFrame.MappedValue = newConstant.AsFloat;
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
        float start = KeyFramesWithValues.Values[0].MappedValue;
        float stop = KeyFramesWithValues.Values[^1].MappedValue;
        newValueDelta["m_Start"].AsFloat = start;
        newValueDelta["m_Stop"].AsFloat = stop;
        valueDeltasArray.Children.Add(newValueDelta);
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        IDictionary<float, List<SerializedAssetsManager.StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr)
    {
        foreach (KeyValuePair<int, KeyFrameSprite> keyframePPtr in KeyFramesWithValues)
        {
            float timeInSeconds = keyframePPtr.Key / 60f;
            if (!streamedFrames.TryGetValue(
                    timeInSeconds,
                    out List<SerializedAssetsManager.StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }

            keyframePPtr.Value.AddDataToStreamedFrames(
                baseBindingIndex,
                keyFrames,
                pPtrMapping,
                convertSpriteReferenceToPPtr);
        }
    }

    internal override void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        MonoScriptCache monoScriptCache,
        HashSet<AssetPPtr> assetsDependencies)
    {
        base.SerializeBindingToUnity(newBinding, monoScriptCache, assetsDependencies);
        newBinding["attribute"].AsUInt = 0;
        AssetTypeValueField script = newBinding["script"];
        script["m_FileID"].AsInt = 0;
        script["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.SpriteRenderer;
        newBinding["customType"].AsByte = 23;
        newBinding["isPPtrCurve"].AsBool = true;
    }
}