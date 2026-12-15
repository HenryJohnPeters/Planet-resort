using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// Gives the mono music loops stereo width on the audio thread (see StereoWidener: L + R is still exactly the
    /// original, so phone speakers are unaffected). Sits next to a music AudioSource; added by AudioDirector.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class MusicWidener : MonoBehaviour
    {
        StereoWidener widener;

        void Awake()
        {
            widener = new StereoWidener(Mathf.Max(8000, AudioSettings.outputSampleRate));
        }

        // Audio thread. No allocation, no Unity API; anything other than plain stereo passes through untouched.
        void OnAudioFilterRead(float[] data, int channels)
        {
            StereoWidener w = widener;
            if (w == null || channels != 2) return;
            w.ProcessInterleaved(data, data.Length >> 1);
        }
    }
}
