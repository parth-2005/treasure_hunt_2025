using UnityEngine;
using UnityEngine.Video;

// This script requires a VideoPlayer component to be on the same GameObject.
[RequireComponent(typeof(VideoPlayer))]
public class VideoController : MonoBehaviour
{
    private VideoPlayer videoPlayer;

    void Awake()
    {
        // Get the VideoPlayer component attached to this GameObject.
        videoPlayer = GetComponent<VideoPlayer>();
    }

    // This public function will be called when the Image Target is found.
    public void PlayVideo()
    {
        if (videoPlayer != null)
        {
            videoPlayer.Play();
        }
    }

    // This public function will be called when the Image Target is lost.
    public void PauseVideo()
    {
        if (videoPlayer != null)
        {
            // Pause is usually better than Stop, as it lets you resume from the same spot.
            videoPlayer.Pause();
        }
    }
}