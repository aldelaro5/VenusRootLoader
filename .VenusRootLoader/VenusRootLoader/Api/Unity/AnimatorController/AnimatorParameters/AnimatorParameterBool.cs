namespace VenusRootLoader.Api.Unity.AnimatorController.AnimatorParameters;

public sealed class AnimatorParameterBool : AnimatorParameter
{
    public bool DefaultValue { get; set; }
    public bool IsTrigger { get; set; }

    public AnimatorParameterBool(bool isTrigger, bool defaultValue)
    {
        DefaultValue = defaultValue;
        IsTrigger = isTrigger;
    }
}