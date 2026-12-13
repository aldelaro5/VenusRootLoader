using AssetsTools.NET;

namespace VenusRootLoader.Api.Unity.AnimationClip;

/// <summary>
/// Represent any of the possible parameter type in an animation event.
/// </summary>
public union AnimationEventParameter(string, float, int);

/// <summary>
/// A deserialized Unity AnimationClip's event used with <see cref="EditableAnimationClip"/>.
/// </summary>
public sealed class EditableAnimationEvent
{
    /// <summary>
    /// The frame number in the clip at which this event will trigger. This assumes 60 frames per seconds.
    /// </summary>
    public int FrameNumberToTrigger { get; set; }

    /// <summary>
    /// The method name to call when the event triggers. This must be an instance method (not static) whose signature is
    /// either parameterless or takes a single parameter of type <see cref="AnimationEventParameter"/>.
    /// </summary>
    public string MethodName { get; set; }

    /// <summary>
    /// The parameter to send when calling <see cref="MethodName"/>. A value of null indicate that <see cref="MethodName"/>
    /// is parameterless.
    /// </summary>
    public AnimationEventParameter? Parameter { get; set; }

    /// <summary>
    /// Creates a new animation event.
    /// </summary>
    /// <param name="frameNumberToTrigger">The frame number to trigger within the <see cref="EditableAnimationClip"/>
    /// assuming 60 frames per second.</param>
    /// <param name="methodName">The name of the method to call when the event is triggers. This must be an instance method
    /// (not static) whose signature is either parameterless or takes a single parameter of type
    /// <see cref="AnimationEventParameter"/>.</param>
    /// <param name="parameter">The parameter to send when calling <see cref="MethodName"/>. A value of null indicate
    /// that <paramref name="methodName"/> is parameterless.</param>
    public EditableAnimationEvent(
        int frameNumberToTrigger,
        string methodName,
        AnimationEventParameter? parameter)
    {
        FrameNumberToTrigger = frameNumberToTrigger;
        MethodName = methodName;
        Parameter = parameter;
    }

    internal static EditableAnimationEvent ReadFromSerialized(AssetTypeValueField animationEvent)
    {
        float time = animationEvent["time"].AsFloat;
        int frameTime = (int)Math.Round(time * 60f);
        string methodName = animationEvent["functionName"].AsString;
        string data = animationEvent["data"].AsString;
        float floatParameter = animationEvent["floatParameter"].AsFloat;
        int intParameter = animationEvent["intParameter"].AsInt;
        AnimationEventParameter? parameter = null;
        if (data != "")
            parameter = data;
        else if (floatParameter != 0)
            parameter = floatParameter;
        else if (intParameter != 0)
            parameter = intParameter;
        EditableAnimationEvent newAnimationEvent = new(frameTime, methodName, parameter);
        return newAnimationEvent;
    }

    internal void SerializeToUnity(AssetTypeValueField animationEvent)
    {
        animationEvent["time"].AsFloat = FrameNumberToTrigger / 60f;
        animationEvent["functionName"].AsString = MethodName;
        switch (Parameter)
        {
            case null:
                break;
            case float f:
                animationEvent["floatParameter"].AsFloat = f;
                break;
            case int i:
                animationEvent["intParameter"].AsInt = i;
                break;
            case string s:
                animationEvent["data"].AsString = s;
                break;
        }
    }
}