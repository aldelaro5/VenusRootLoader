namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

/// <summary>
/// An <see cref="AnimatorParameter"/> of type bool or trigger.
/// </summary>
public sealed class AnimatorParameterBool : AnimatorParameter
{
    /// <summary>
    /// The default value of this parameter.
    /// </summary>
    public bool DefaultValue { get; set; }

    /// <summary>
    /// Whether this parameter is a trigger or not. While Unity presents triggers and bool parameters differently, they
    /// are internally the same. The only difference is how the value is set.
    /// </summary>
    public bool IsTrigger { get; set; }

    /// <summary>
    /// Creates a new bool or trigger animator parameter for use in a deserialized AnimatorController.
    /// </summary>
    /// <param name="isTrigger">Whether this parameter is a trigger or bool type.</param>
    /// <param name="defaultValue">The default value of this parameter.</param>
    public AnimatorParameterBool(bool isTrigger, bool defaultValue)
    {
        DefaultValue = defaultValue;
        IsTrigger = isTrigger;
    }
}