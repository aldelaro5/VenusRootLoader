using AssetsTools.NET;
using AssetsTools.NET.Extra;
using VenusRootLoader.LeavesInternals;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public closed class EditableAnimatorParameter
{
    internal static EditableAnimatorParameter ReadFromSerialized(
        AssetTypeValueField parameter,
        AssetTypeValueField parametersDefaultValues,
        out uint crc32ParameterName)
    {
        crc32ParameterName = parameter["m_ID"].AsUInt;
        EditableAnimatorParameter editableParameter = parameter["m_Type"].AsUInt switch
        {
            1 => new EditableFloatAnimatorParameter(
                parametersDefaultValues["m_FloatValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsFloat),
            3 => new EditableIntAnimatorParameter(
                parametersDefaultValues["m_IntValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsInt),
            4 => new EditableBoolAnimatorParameter(
                false,
                parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            9 => new EditableBoolAnimatorParameter(
                true,
                parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            _ => throw new ArgumentOutOfRangeException()
        };
        return editableParameter;
    }

    internal void SerializeToUnity(
        string name,
        AssetTypeValueField parameterData,
        AssetTypeValueField floatDefaultValues,
        AssetTypeValueField intDefaultValues,
        AssetTypeValueField boolDefaultValues,
        IDictionary<uint, string> tosEntries)
    {
        uint crc32Name = Crc32Algorithm.HashUtf8(name);
        tosEntries[crc32Name] = name;
        parameterData["m_ID"].AsUInt = crc32Name;
        switch (this)
        {
            case EditableFloatAnimatorParameter floatParameter:
                parameterData["m_Type"].AsUInt = 1;
                AssetTypeValueField newFloatDefault =
                    ValueBuilder.DefaultValueFieldFromArrayTemplate(floatDefaultValues);
                newFloatDefault.AsFloat = floatParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)floatDefaultValues.AsArray.size;
                floatDefaultValues.Children.Add(newFloatDefault);
                break;
            case EditableIntAnimatorParameter intParameter:
                parameterData["m_Type"].AsUInt = 3;
                AssetTypeValueField newIntDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(intDefaultValues);
                newIntDefault.AsInt = intParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)intDefaultValues.AsArray.size;
                intDefaultValues.Children.Add(newIntDefault);
                break;
            case EditableBoolAnimatorParameter trueFalseParameter:
                parameterData["m_Type"].AsUInt = trueFalseParameter.IsTrigger ? 9u : 4u;
                AssetTypeValueField newBoolDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(boolDefaultValues);
                newBoolDefault.AsBool = trueFalseParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)boolDefaultValues.AsArray.size;
                boolDefaultValues.Children.Add(newBoolDefault);
                break;
        }
    }
}

public sealed class EditableBoolAnimatorParameter : EditableAnimatorParameter
{
    public bool DefaultValue { get; set; }
    public bool IsTrigger { get; set; }

    public EditableBoolAnimatorParameter(bool isTrigger, bool defaultValue)
    {
        DefaultValue = defaultValue;
        IsTrigger = isTrigger;
    }
}

public sealed class EditableFloatAnimatorParameter : EditableAnimatorParameter
{
    public float DefaultValue { get; set; }

    public EditableFloatAnimatorParameter(float defaultValue)
    {
        DefaultValue = defaultValue;
    }
}

public sealed class EditableIntAnimatorParameter : EditableAnimatorParameter
{
    public int DefaultValue { get; set; }

    public EditableIntAnimatorParameter(int defaultValue)
    {
        DefaultValue = defaultValue;
    }
}