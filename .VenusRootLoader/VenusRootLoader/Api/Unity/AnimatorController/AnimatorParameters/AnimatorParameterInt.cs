namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

public sealed class AnimatorParameterInt : AnimatorParameter
{
    public int DefaultValue { get; set; }

    public AnimatorParameterInt(int defaultValue)
    {
        DefaultValue = defaultValue;
    }
}