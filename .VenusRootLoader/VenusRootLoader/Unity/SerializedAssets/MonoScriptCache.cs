using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace VenusRootLoader.Unity.SerializedAssets;

/// <summary>
/// A cache to hold the PPtr of the MonoScript the game uses for animations.
/// </summary>
internal sealed class MonoScriptCache
{
    /// <summary>
    /// A mapping of MonoScript names to their matching PPtr.
    /// </summary>
    internal readonly Dictionary<string, AssetPPtr> ScriptNamesToPPtr = [];

    /// <summary>
    /// Initialize the MonoScript cache from the game's globalmanagers.assets file.
    /// </summary>
    /// <param name="manager">The assets manager.</param>
    /// <param name="globalManagerAssetsFileInstance">The globalmanagers.assets file instance of the game's data.unity3d.</param>
    /// <param name="fileId">The file id that will be used to reference globalmanagers.assets in the PPtrs in the cache.</param>
    internal void Init(AssetsManager manager, AssetsFileInstance globalManagerAssetsFileInstance, int fileId)
    {
        List<AssetFileInfo> scripts = globalManagerAssetsFileInstance.file.GetAssetsOfType(AssetClassID.MonoScript);
        foreach (AssetFileInfo scriptFile in scripts)
        {
            AssetTypeValueField script = manager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
            if (script["m_AssemblyName"].AsString != "Assembly-CSharp.dll")
                continue;
            ScriptNamesToPPtr.Add(script["m_Name"].AsString, new(fileId, scriptFile.PathId));
        }
    }
}