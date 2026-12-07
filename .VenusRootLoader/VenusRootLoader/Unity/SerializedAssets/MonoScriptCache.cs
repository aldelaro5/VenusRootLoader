using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace VenusRootLoader.Unity.SerializedAssets;

internal sealed class MonoScriptCache
{
    internal readonly Dictionary<string, long> ScriptNamesToPathId = [];

    internal void Init(AssetsManager manager, AssetsFileInstance globalManagerAssetsFileInstance)
    {
        List<AssetFileInfo> scripts = globalManagerAssetsFileInstance.file.GetAssetsOfType(AssetClassID.MonoScript);
        foreach (AssetFileInfo scriptFile in scripts)
        {
            AssetTypeValueField script = manager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
            if (script["m_AssemblyName"].AsString != "Assembly-CSharp.dll")
                continue;
            ScriptNamesToPathId.Add(script["m_Name"].AsString, scriptFile.PathId);
        }
    }
}