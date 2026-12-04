using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class VideoFondoWebGL : MonoBehaviour
{
    public string nombreVideoStreamingAssets = "FondoMenu.mp4";

    private VideoPlayer videoPlayer;

    private void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null || string.IsNullOrWhiteSpace(nombreVideoStreamingAssets)) return;

        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = Application.streamingAssetsPath.TrimEnd('/') + "/" + nombreVideoStreamingAssets.Trim().TrimStart('/');
        videoPlayer.isLooping = true;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

        videoPlayer.prepareCompleted -= AlPrepararVideo;
        videoPlayer.prepareCompleted += AlPrepararVideo;
        videoPlayer.Prepare();
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= AlPrepararVideo;
        }
    }

    private void AlPrepararVideo(VideoPlayer vp)
    {
        if (vp != null)
        {
            vp.Play();
        }
    }
}
