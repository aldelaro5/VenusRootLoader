namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

/// <summary>
/// An <see cref="AnimatorParameter"/> of type float.
/// </summary>
public sealed class AnimatorParameterFloat : AnimatorParameter
{
    /// <summary>
    /// The default value of this parameter.
    /// </summary>
    public float DefaultValue { get; set; }

    /// <summary>
    /// Creates a new float animator parameter for use in a deserialized AnimatorController.
    /// </summary>
    /// <param name="defaultValue">The default value of the parameter.</param>
    public AnimatorParameterFloat(float defaultValue)
    {
        DefaultValue = defaultValue;
    }
}