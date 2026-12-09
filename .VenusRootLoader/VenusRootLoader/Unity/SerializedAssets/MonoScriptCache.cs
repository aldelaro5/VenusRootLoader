using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace VenusRootLoader.Unity.SerializedAssets;

internal sealed class MonoScriptCache
{
    internal readonly Dictionary<string, AssetPPtr> ScriptNamesToPPtr = [];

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