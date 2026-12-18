using UnityEngine;

namespace BoomSmash
{
    /// On the listener, as in Royal Smash: whatever plays together never goes past full scale, so a shot under a falling stack
    /// stays whole instead of being clipped away. Down at once, back up over a fifth of a second. Runs on the audio thread.
    public class BSSoundLimiter : MonoBehaviour
    {
        const float Threshold = 0.85f;
        float _gain = 1f, _release;

        void Awake() => _release = 1f / (0.2f * Mathf.Max(8000, AudioSettings.outputSampleRate));

        void OnAudioFilterRead(float[] data, int channels)
        {
            float peak = 0f;
            foreach (float d in data) peak = Mathf.Max(peak, Mathf.Abs(d));
            float target = peak * _gain > Threshold ? Threshold / peak : 1f;
            int frames = data.Length / Mathf.Max(1, channels);
            float from = _gain, to = target < from ? target : Mathf.Min(target, from + _release * frames);
            for (int f = 0, i = 0; f < frames; f++)
            {
                float g = target < from ? to : from + (to - from) * (f + 1) / frames;
                for (int c = 0; c < channels; c++, i++) data[i] *= g;
            }
            _gain = to;
        }
    }
}
