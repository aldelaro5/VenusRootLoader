namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

/// <summary>
/// A limited interface to a <see cref="KeyFrameWithValueCollection{T}"/> where only the information and utilities related
/// to the key frames times are accessible.
/// </summary>
public interface IKeyFrameCollection
{
    /// <summary>
    /// The sorted list of frame numbers of all key frames assuming 60 frames per seconds.
    /// </summary>
    IList<int> FrameNumbers { get; }

    /// <summary>
    /// The amount of key frames present.
    /// </summary>
    int Count { get; }

    /// <inheritdoc cref="IDictionary{TKey,TValue}.ContainsKey"/>
    bool ContainsKey(int key);

    /// <inheritdoc cref="IDictionary{TKey,TValue}.Remove(TKey)"/>
    bool Remove(int key);

    /// <summary>
    /// Move a key frame to a new frame number.
    /// </summary>
    /// <param name="existingFrame">The frame number of the key frame to move assuming 60 frames per second.</param>
    /// <param name="newFrame">The new frame number to move the key frame to assuming 60 frames per second.</param>
    void MoveKeyFrame(int existingFrame, int newFrame);

    /// <summary>
    /// Changes all the key frames times to fit within a new frame count assuming 60 frames per seconds. The relative
    /// positioning of all key frames within the existing duration are preserved as much as possible.
    /// </summary>
    /// <param name="newFrameCount">The new frame count. If the new duration is too small, all the key frames will appear
    /// next to each other starting at frame 0. A value of 0 will force this behavior.</param>
    void ScaleKeyFramesToDuration(int newFrameCount);
}