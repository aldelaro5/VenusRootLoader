using AssetsTools.NET;
using UnityEngine;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip;

public sealed class EditableAnimationKeyframeFloat
{
    public float InSlope { get; set; }
    public float OutSlope { get; set; }
    public float Value { get; set; }

    public EditableAnimationKeyframeFloat(
        float inSlope,
        float outSlope,
        float value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<SerializedAssetsManager.StreamedCurveKey> streamedCurveKeys)
    {
        streamedCurveKeys.Add(
            new()
            {
                BindingIndex = (uint)baseBindingIndex,
                InSlope = InSlope,
                OutSlope = OutSlope,
                Value = Value
            });
    }
}

public sealed class EditableAnimationKeyframeVector
{
    public Vector3 InSlope { get; set; }
    public Vector3 OutSlope { get; set; }
    public Vector3 Value { get; set; }

    public EditableAnimationKeyframeVector(
        Vector3 inSlope,
        Vector3 outSlope,
        Vector3 value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<SerializedAssetsManager.StreamedCurveKey> streamedCurveKeys)
    {
        for (int j = 0; j < 3; j++)
        {
            streamedCurveKeys.Add(
                new()
                {
                    BindingIndex = (uint)(baseBindingIndex + j),
                    InSlope = InSlope[j],
                    OutSlope = OutSlope[j],
                    Value = Value[j]
                });
        }
    }
}

public sealed class EditableAnimationKeyframeAsset
{
    public SpriteAssetReference? Value { get; set; }
    internal float MappedValue { get; set; }

    public EditableAnimationKeyframeAsset(SpriteAssetReference? value)
    {
        Value = value;
    }

    internal void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<SerializedAssetsManager.StreamedCurveKey> streamedCurveKeys,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr)
    {
        SerializedAssetsManager.StreamedCurveKey newCurveKey = new()
        {
            BindingIndex = (uint)baseBindingIndex,
            InSlope = 0,
            OutSlope = 0,
            Value = pPtrMapping.Count
        };
        streamedCurveKeys.Add(newCurveKey);
        pPtrMapping.Add(convertSpriteReferenceToPPtr(Value));
        MappedValue = newCurveKey.Value;
    }
}