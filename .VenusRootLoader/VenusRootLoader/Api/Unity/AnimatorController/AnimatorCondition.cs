using AssetsTools.NET;
using CommunityToolkit.Diagnostics;
using System.IO.Hashing;
using System.Text;
using VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

namespace VenusRootLoader.Api.Unity.AnimatorController;

/// <summary>
/// A predicate to check for an <see cref="AnimatorCondition"/>.
/// </summary>
public enum AnimationConditionMode
{
    /// <summary>
    /// Checks that the associated parameter is true assuming it is a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsTrue = 1,

    /// <summary>
    /// Checks that the associated parameter is false assuming it is a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsFalse = 2,

    /// <summary>
    /// Checks that the associated parameter is greater than the value threshold assuming it is not a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsGreaterThanValue = 3,

    /// <summary>
    /// Checks that the associated parameter is less than the value threshold assuming it is not a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsLessThanValue = 4,

    /// <summary>
    /// Checks that the associated parameter is equal to the value threshold assuming it is not a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsEqualToValue = 6,

    /// <summary>
    /// Checks that the associated parameter is not equal to the value threshold assuming it is not a <see cref="AnimatorParameterBool"/>.
    /// </summary>
    ParameterIsNotEqualToValue = 7
}

/// <summary>
/// A deserialized Unity animator condition used in <see cref="AnimatorTransition"/> that must be met in order for the
/// transition to occur.
/// </summary>
public sealed class AnimatorCondition
{
    /// <summary>
    /// The parameter whose value will determine if this condition is fulfilled or not. This must belong in the same controller
    /// as this condition.
    /// </summary>
    public AnimatorParameter Parameter { get; set; }

    /// <summary>
    /// The type of predicate to test whether <see cref="Parameter"/> fulfills it or not.
    /// </summary>
    public AnimationConditionMode Mode { get; set; }

    /// <summary>
    /// When applicable, the value associated with the <see cref="Mode"/> to check against. If this isn't applicable, this
    /// property has no effect in the game.
    /// </summary>
    public float FloatValueThreshold { get; set; }

    /// <summary>
    /// Creates a new condition with specified parameter and mode without a value threshold.
    /// </summary>
    /// <param name="parameter">The parameter associated with the condition.</param>
    /// <param name="mode">The mode associated with the condition.</param>
    public AnimatorCondition(AnimatorParameter parameter, AnimationConditionMode mode)
    {
        Parameter = parameter;
        Mode = mode;
    }

    /// <summary>
    /// Creates a new condition with specified parameter, mode and value threshold.
    /// </summary>
    /// <param name="parameter">The parameter associated with the condition.</param>
    /// <param name="mode">The mode associated with the condition.</param>
    /// <param name="floatValueThreshold">The value threshold associated with the condition.</param>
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