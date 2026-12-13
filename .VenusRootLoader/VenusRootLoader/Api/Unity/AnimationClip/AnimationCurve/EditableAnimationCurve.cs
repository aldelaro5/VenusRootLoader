using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;
using VenusRootLoader.Api.Unity.AssetReference;
using VenusRootLoader.Unity.SerializedAssets;

namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve;

public closed class EditableAnimationCurve
{
    public string GameObjectPath { get; set; }
    public abstract IKeyFrameCollection KeyFrames { get; }

    internal abstract Lazy<bool> IsConstantCurve { get; }

    internal abstract void FillConstants(
        AssetTypeValueField constantsArray,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr);

    internal abstract void FillValueDeltas(AssetTypeValueField valueDeltasArray);

    internal abstract void AddKeyFramesToStreamedCurveKey(
        int baseBindingIndex,
        IDictionary<float, List<SerializedAssetsManager.StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping,
        Func<SpriteAssetReference?, AssetPPtr> convertSpriteReferenceToPPtr);

    protected EditableAnimationCurve(string path) => GameObjectPath = path;

    internal virtual void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        MonoScriptCache monoScriptCache,
        HashSet<AssetPPtr> assetsDependencies)
    {
        newBinding["path"].AsUInt = string.IsNullOrEmpty(GameObjectPath)
            ? 0
            : Crc32.HashToUInt32(Encoding.UTF8.GetBytes(GameObjectPath));
    }

    internal static EditableAnimationCurve ReadCurveFromSerialized(
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance,
        AssetTypeValueField curveBinding,
        Crc32Cache crc32Cache)
    {
        string path = crc32Cache.GameObjectPaths[curveBinding["path"].AsUInt];
        AssetClassID typeId = (AssetClassID)curveBinding["typeID"].AsInt;
        EditableAnimationCurve editableCurve = typeId switch
        {
            AssetClassID.GameObject => new EditableAnimationFieldBoundCurve(
                path,
                crc32Cache.GameObjectFieldsByCrc32[curveBinding["attribute"].AsUInt],
                FieldCurveBindingType.GameObject),
            AssetClassID.Transform => new EditableAnimationTransformCurve(
                path,
                (TransformCurveType)curveBinding["attribute"].AsUInt),
            AssetClassID.MeshCollider => new EditableAnimationFieldBoundCurve(
                path,
                crc32Cache.MeshColliderFieldsByCrc32[curveBinding["attribute"].AsUInt],
                FieldCurveBindingType.MeshCollider),
            AssetClassID.MonoBehaviour => EditableAnimationFieldBoundCurve.GetScriptCurve(
                curveBinding,
                path,
                assetsManager,
                globalManagerAssetsFileInstance,
                crc32Cache),
            AssetClassID.SpriteRenderer => curveBinding["attribute"].AsUInt == 0
                ? new EditableAnimationSpriteCurve(path)
                : new EditableAnimationFieldBoundCurve(
                    path,
                    crc32Cache.SpriteRendererFieldsByCrc32[curveBinding["attribute"].AsUInt],
                    FieldCurveBindingType.SpriteRenderer),
            _ => ThrowHelper.ThrowArgumentException<EditableAnimationCurve>()
        };
        return editableCurve;
    }
}