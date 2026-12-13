using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;

namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

/// <summary>
/// A deserialized Unity AnimatorController's parameter. In the base game, only <see cref="MainManager.AnimIDs.MimicSpider"/>'s
/// controller uses this Unity feature. This is the base type, cast to the specific type to access its parameter type and
/// default value.
/// </summary>
public closed class AnimatorParameter
{
    internal static AnimatorParameter ReadFromSerialized(
        AssetTypeValueField parameter,
        AssetTypeValueField parametersDefaultValues,
        out uint crc32ParameterName)
    {
        crc32ParameterName = parameter["m_ID"].AsUInt;
        AnimatorParameter newParameter = parameter["m_Type"].AsUInt switch
        {
            1 => new AnimatorParameterFloat(
                parametersDefaultValues["m_FloatValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsFloat),
            3 => new AnimatorParameterInt(
                parametersDefaultValues["m_IntValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsInt),
            4 => new AnimatorParameterBool(
                false,
                parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            9 => new AnimatorParameterBool(
                true,
                parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<AnimatorParameter>()
        };
        return newParameter;
    }

    internal void SerializeToUnity(
        string name,
        AssetTypeValueField parameterData,
        AssetTypeValueField floatDefaultValues,
        AssetTypeValueField intDefaultValues,
        AssetTypeValueField boolDefaultValues,
        IDictionary<uint, string> tosEntries)
    {
        uint crc32Name = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(name));
        tosEntries[crc32Name] = name;
        parameterData["m_ID"].AsUInt = crc32Name;
        switch (this)
        {
            case AnimatorParameterFloat floatParameter:
                parameterData["m_Type"].AsUInt = 1;
                AssetTypeValueField newFloatDefault =
                    ValueBuilder.DefaultValueFieldFromArrayTemplate(floatDefaultValues);
                newFloatDefault.AsFloat = floatParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)floatDefaultValues.AsArray.size;
                floatDefaultValues.Children.Add(newFloatDefault);
                break;
            case AnimatorParameterInt intParameter:
                parameterData["m_Type"].AsUInt = 3;
                AssetTypeValueField newIntDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(intDefaultValues);
                newIntDefault.AsInt = intParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)intDefaultValues.AsArray.size;
                intDefaultValues.Children.Add(newIntDefault);
                break;
            case AnimatorParameterBool trueFalseParameter:
                parameterData["m_Type"].AsUInt = trueFalseParameter.IsTrigger ? 9u : 4u;
                AssetTypeValueField newBoolDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(boolDefaultValues);
                newBoolDefault.AsBool = trueFalseParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)boolDefaultValues.AsArray.size;
                boolDefaultValues.Children.Add(newBoolDefault);
                break;
        }
    }
}