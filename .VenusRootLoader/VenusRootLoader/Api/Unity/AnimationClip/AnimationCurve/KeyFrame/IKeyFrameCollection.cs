namespace VenusRootLoader.Api.Unity.AnimationClip.AnimationCurve.KeyFrame;

public interface IKeyFrameCollection
{
    IList<int> FrameNumbers { get; }
    int Count { get; }
    bool ContainsKey(int key);
    bool Remove(int key);
    void MoveKeyFrame(int existingFrame, int newFrame);
    void ScaleKeyFramesToDuration(int newFrameCount);
}