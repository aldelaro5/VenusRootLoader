using CommunityToolkit.Diagnostics;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Patching;
using Object = UnityEngine.Object;

namespace VenusRootLoader.Unity.AssetLoading;

/// <summary>
/// An <see cref="IAssetLoader{TObject}"/> that pulls the asset from the base game's resources.
/// </summary>
/// <typeparam name="TObject"><inheritdoc/></typeparam>
internal sealed class AssetLoaderFromResources<TObject> : IAssetLoader<TObject>
    where TObject : Object
{
    internal string ResourcesPath { get; }
    internal int? ArrayIndex { get; }

    /// <summary>
    /// Creates a lazily loaded asset that will be loaded from the base game's resources.
    /// </summary>
    /// <param name="resourcesPath">The path within the base game resources to pull the asset from. If the asset doesn't exist, <see cref="LoadAsset"/> will throw an exception when called.</param>
    internal AssetLoaderFromResources(string resourcesPath)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = null;
    }

    /// <summary>
    /// Creates a lazily loaded asset from an array that will be loaded from the base game's resources.
    /// </summary>
    /// <param name="resourcesPath">The path within the base game resources to pull the asset array from.</param>
    /// <param name="arrayIndex">The index of the asset array to pull the asset from.</param>
    internal AssetLoaderFromResources(string resourcesPath, int arrayIndex)
    {
        ResourcesPath = resourcesPath;
        ArrayIndex = arrayIndex;
    }

    public TObject LoadAsset()
    {
        if (ArrayIndex is null)
        {
            TObject? asset = (TObject?)DmdICalls.UnityEngineResourcesLoad.Unpatched.Invoke(
                null,
                [ResourcesPath, typeof(TObject)]);
            if (asset == null)
                ThrowHelper.ThrowInvalidOperationException($"The resource at {ResourcesPath} does not exist.");
            return asset;
        }

        Object[]? assetArray = (Object[]?)DmdICalls.UnityEngineResourcesLoadAll.Unpatched.Invoke(
            null,
            [ResourcesPath, typeof(TObject)]);
        if (assetArray is null || assetArray.Length <= ArrayIndex)
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The resource at {ResourcesPath} - array index {ArrayIndex} does not exist.");
        }

        return (TObject)assetArray[ArrayIndex.Value];
    }
}