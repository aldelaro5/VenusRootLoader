using AssetsTools.NET;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

public sealed class KeyFrameSprite : KeyFrame
{
    public SpriteAssetReference? Value { get; set; }
    internal float MappedValue { get; set; }

    public KeyFrameSprite(SpriteAssetReference? value)
    {
        Value = value;
    }

    internal void AddDataToStreamedCurveKey(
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