namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

public sealed class AnimatorParameterFloat : AnimatorParameter
{
    public float DefaultValue { get; set; }

    public AnimatorParameterFloat(float defaultValue)
    {
        DefaultValue = defaultValue;
    }
}