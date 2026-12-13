using AssetsTools.NET;
using AssetsTools.NET.Extra;
using UnityEngine;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame.KeyFrameWithValueCollection;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

/// <summary>
/// A type of transform curve that describes what part of the <see cref="Transform"/> the curve animates.
/// </summary>
public enum TransformCurveType
{
    /// <summary>
    /// Indicates this curve animates the position of the <see cref="Transform"/>.
    /// </summary>
    Position = 1,

    /// <summary>
    /// Indicates this curve animates the scale of the <see cref="Transform"/>.
    /// </summary>
    Scale = 3,

    /// <summary>
    /// Indicates this curve animates the rotation (Euler) of the <see cref="Transform"/>. Animating the rotation by
    /// Quaternion is not supported.
    /// </summary>
    Rotation = 4
}

/// <summary>
/// An <see cref="EditableAnimationCurve"/> that animates part of a <see cref="Transform"/> to move, scale or rotate it.
/// </summary>
public sealed class EditableAnimationTransformCurve : EditableAnimationCurve
{
    /// <summary>
    /// The type of transform curve that describes what part of the <see cref="Transform"/> is animated by this curve.
    /// </summary>
    public TransformCurveType CurveType { get; set; }

    public override IKeyFrameCollection KeyFrames => KeyFramesWithValues;

    /// <summary>
    /// The key frames of this curve alongside their <see cref="Vector3"/> values and slope values.
    /// </summary>
    public KeyFrameWithVector3ValueCollection KeyFramesWithValues { get; } = [];

    /// <summary>
    /// Creates a new animation curve that animates part of a <see cref="Transform"/>.
    /// </summary>
    /// <param name="gameObjectPath">The <see cref="GameObject"/> path to animate relative to where the <see cref="Animator"/> is.</param>
    /// <param name="curveType">The type of transform curve that describes what part of the transform will get animated by this curve.</param>
    public EditableAnimationTransformCurve(string gameObjectPath, TransformCurveType curveType)
        : base(gameObjectPath)
    {
        CurveType = curveType;
    }

    internal override Lazy<bool> IsConstantCurve => new(() => KeyFramesWithValues.Values.All(x =>
        x.Value == KeyFramesWithValues.Values[0].Value &&
        x.InSlope == Vector3.zero &&
        x.OutSlope.x is 0 or float.PositiveInfinity &&
        x.OutSlope.y is 0 or float.PositiveInfinity &&
        x.OutSlope.z is 0 or float.PositiveInfinity));

    internal override void FillConstants(
        AssetTypeValueField constantsArray,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr)
    {
        for (int j = 0; j < 3; j++)
        {
            AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
            newConstant.AsFloat = KeyFramesWithValues.Values[0].Value[j];
            constantsArray.Children.Add(newConstant);
        }
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        IList<KeyFrameVector3> orderedFrames = KeyFramesWithValues.Values;
        for (int j = 0; j < 3; j++)
        {
            AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
            float start = orderedFrames[0].Value[j];
            float stop = orderedFrames[^1].Value[j];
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
    }

    internal override void AddKeyFramesToStreamedCurveKey(
        int baseBindingIndex,
        IDictionary<float, List<SerializedAssetsManager.StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr)
    {
        foreach (KeyValuePair<int, KeyFrameVector3> keyframeVector in KeyFramesWithValues)
        {
            float timeInSeconds = keyframeVector.Key / 60f;
            if (!streamedFrames.TryGetValue(
                    timeInSeconds,
                    out List<SerializedAssetsManager.StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }

            keyframeVector.Value.AddDataToStreamedCurveKey(baseBindingIndex, keyFrames);
        }
    }

    internal override void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        MonoScriptCache monoScriptCache,
        HashSet<AssetPPtr> assetsDependencies)
    {
        base.SerializeBindingToUnity(newBinding, monoScriptCache, assetsDependencies);
        newBinding["attribute"].AsUInt = (uint)CurveType;
        AssetTypeValueField script = newBinding["script"];
        script["m_FileID"].AsInt = 0;
        script["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.Transform;
        newBinding["customType"].AsByte = (byte)(CurveType == TransformCurveType.Rotation ? 4 : 0);
        newBinding["isPPtrCurve"].AsBool = false;
    }
}