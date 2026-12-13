using AssetsTools.NET;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

/// <summary>
/// A key frame containing a <see cref="SpriteAssetReference"/> as value.
/// </summary>
public sealed class KeyFrameSprite : KeyFrame
{
    /// <summary>
    /// The sprite associated with this key frame.
    /// </summary>
    public SpriteAssetReference? Value { get; set; }

    internal float MappedValue { get; set; }

    /// <summary>
    /// Creates a new sprite key frame.
    /// </summary>
    /// <param name="value">The sprite value associated with this key frame.</param>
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
        // Sprite key frames always have 0 as slope values.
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