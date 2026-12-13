namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

/// <summary>
/// An <see cref="AnimatorParameter"/> of type int.
/// </summary>
public sealed class AnimatorParameterInt : AnimatorParameter
{
    /// <summary>
    /// The default value of this parameter.
    /// </summary>
    public int DefaultValue { get; set; }

    /// <summary>
    /// Creates a new int animator parameter for use in a deserialized AnimatorController.
    /// </summary>
    /// <param name="defaultValue">The default value of the parameter.</param>
    public AnimatorParameterInt(int defaultValue)
    {
        DefaultValue = defaultValue;
    }
}