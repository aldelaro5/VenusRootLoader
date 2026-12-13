using AssetsTools.NET;
using AssetsTools.NET.Extra;
using UnityEngine;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

/// <summary>
/// An <see cref="EditableAnimationCurve"/> that animates the sprite of a <see cref="SpriteRenderer"/>. This is not to be
/// confused with a <see cref="EditableAnimationFieldBoundCurve"/> of type <see cref="FieldCurveBindingType.SpriteRenderer"/>
/// which animates the field of a <see cref="SpriteRenderer"/>, this curve subtype animates the sprite itself.
/// </summary>
public sealed class EditableAnimationSpriteCurve : EditableAnimationCurve
{
    public override IKeyFrameCollection KeyFrames => KeyFramesWithValues;

    /// <summary>
    /// The key frames of this curve alongside their sprite values and slope values.
    /// </summary>
    public KeyFrameWithSpriteValueCollection KeyFramesWithValues { get; } = [];

    /// <summary>
    /// Creates a new animation curve that animates the sprite of a <see cref="SpriteRenderer"/>.
    /// </summary>
    /// <param name="gameObjectPath">The <see cref="GameObject"/> path to animate relative to where the <see cref="Animator"/> is.</param>
    public EditableAnimationSpriteCurve(string gameObjectPath) : base(gameObjectPath) { }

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

    internal override void AddKeyFramesToStreamedCurveKey(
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

            keyframePPtr.Value.AddDataToStreamedCurveKey(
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