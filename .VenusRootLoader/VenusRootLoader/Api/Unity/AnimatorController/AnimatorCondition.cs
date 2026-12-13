using AssetsTools.NET;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

public enum AnimationConditionMode
{
    ParameterIsTrue = 1,
    ParameterIsFalse = 2,
    ParameterIsGreaterThanValue = 3,
    ParameterIsLessThanValue = 4,
    ParameterIsEqualToValue = 6,
    ParameterIsNotEqualToValue = 7
}

public sealed class AnimatorCondition
{
    public AnimatorParameter Parameter { get; set; }
    public AnimationConditionMode Mode { get; set; }
    public float FloatValueThreshold { get; set; }

    public AnimatorCondition(AnimatorParameter parameter, AnimationConditionMode mode)
    {
        Parameter = parameter;
        Mode = mode;
    }

    public AnimatorCondition(AnimatorParameter parameter, AnimationConditionMode mode, float floatValueThreshold)
    {
        Parameter = parameter;
        Mode = mode;
        FloatValueThreshold = floatValueThreshold;
    }

    internal static AnimatorCondition ReadFromSerialized(
        Dictionary<uint, AnimatorParameter> parametersByCrc32,
        AssetTypeValueField condition)
    {
        AssetTypeValueField conditionData = condition["data"];
        uint crc32ParameterName = conditionData["m_EventID"].AsUInt;
        AnimationConditionMode mode = (AnimationConditionMode)conditionData["m_ConditionMode"].AsUInt;

        AnimatorCondition stateTransitionCondition = new(
            parametersByCrc32[crc32ParameterName],
            mode,
            conditionData["m_EventThreshold"].AsFloat);
        return stateTransitionCondition;
    }

    internal void SerializeToUnity(
        AssetTypeValueField conditionData,
        Dictionary<AnimatorParameter, string> parametersToNames)
    {
        if (!parametersToNames.TryGetValue(Parameter, out string parameterName))
        {
            ThrowHelper.ThrowInvalidOperationException(
                "This parameter does not exist on the controller of this condition.");
        }

        conditionData["m_EventID"].AsUInt = Crc32.HashToUInt32(Encoding.UTF8.GetBytes(parameterName));
        conditionData["m_ConditionMode"].AsInt = (int)Mode;
        conditionData["m_EventThreshold"].AsFloat = FloatValueThreshold;
    }
}