using System.Collections;
using UnityEngine;

namespace Fener
{
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        AudioSource music, fx, amb, drone;

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set { PlayerPrefs.SetInt("sound", value ? 1 : 0); if (I) I.Apply(); }
        }

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("music", 1) == 1;
            set { PlayerPrefs.SetInt("music", value ? 1 : 0); if (I) I.Apply(); }
        }

        void Awake()
        {
            I = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = 0.35f;
            fx = gameObject.AddComponent<AudioSource>();
            music.clip = GameAssets.Clip("Audio/Music/pirate1uf");
            amb = gameObject.AddComponent<AudioSource>(); amb.loop = true; amb.volume = 0f;
            drone = gameObject.AddComponent<AudioSource>(); drone.loop = true; drone.volume = 0f;
            drone.clip = MakeDrone();
            Apply();
        }

        void Apply()
        {
            fx.mute = !SoundOn;
            amb.mute = !SoundOn;
            drone.mute = !MusicOn;
            music.mute = !MusicOn;
            if (music.clip && !music.isPlaying) music.Play();
        }

        // ---------- ambience: generated in code, no audio files needed ----------
        static AudioClip waves, storm;
        float ambTarget, droneTarget, musicTarget = 0.35f;

        /// Sets the background mood for a level (or the menu with weather Clear, boss false).
        public static void Mood(Weather w, bool boss)
        {
            if (!I) return;
            var clip = w == Weather.Storm ? (storm ??= MakeNoise("Storm", true)) : (waves ??= MakeNoise("Waves", false));
            if (I.amb.clip != clip) { I.amb.clip = clip; I.amb.Play(); }
            I.ambTarget = w == Weather.Storm ? 0.5f : 0.32f;
            I.droneTarget = boss ? 0.3f : 0f;
            if (boss && !I.drone.isPlaying) I.drone.Play();
            I.music.pitch = boss ? 0.86f : w == Weather.Night ? 0.94f : 1f;
            I.musicTarget = boss ? 0.42f : w == Weather.Night ? 0.25f : 0.35f;
        }

        void Update()
        {
            float k = Time.unscaledDeltaTime * 0.8f;
            amb.volume = Mathf.MoveTowards(amb.volume, ambTarget, k);
            drone.volume = Mathf.MoveTowards(drone.volume, droneTarget, k * 0.5f);
            music.volume = Mathf.MoveTowards(music.volume, musicTarget, k * 0.5f);
        }

        /// Filtered noise with a slow swell: waves (soft, low) or storm (wind gusts + rain hiss).
        static AudioClip MakeNoise(string name, bool stormy)
        {
            int rate = 22050, len = rate * 12;
            var data = new float[len];
            var rng = new System.Random(stormy ? 7 : 3);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;   // 0..1 over the loop, so envelopes wrap seamlessly
                float white = (float)(rng.NextDouble() * 2 - 1);
                float swell, v;
                if (!stormy)
                {
                    lp += (white - lp) * 0.035f;            // deep rumble
                    lp2 += (white - lp2) * 0.18f;           // brighter wash
                    // three wave swells per loop, each crashing then receding
                    float ph = (t * 3f) % 1f;
                    swell = Mathf.Pow(Mathf.Sin(ph * Mathf.PI), 2.5f);
                    v = lp * 3.2f * (0.35f + 0.65f * swell) + lp2 * 0.55f * swell * swell;
                }
                else
                {
                    lp += (white - lp) * (0.05f + 0.1f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 8f)));   // wind whistle
                    float gust = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 6f + Mathf.Sin(t * Mathf.PI * 4f)), 2f);
                    v = lp * 2.6f * gust + white * 0.09f;   // + rain hiss
                }
                data[i] = Mathf.Clamp(v, -1f, 1f) * 0.7f;
            }
            // short crossfade at the seam so the loop never clicks
            int fade = rate / 4;
            for (int i = 0; i < fade; i++) { float a = i / (float)fade; data[i] = data[i] * a + data[len - fade + i] * (1 - a); }
            var clip = AudioClip.Create(name, len - fade, 1, rate, false);
            var trimmed = new float[len - fade]; System.Array.Copy(data, trimmed, len - fade);
            clip.SetData(trimmed, 0);
            return clip;
        }

        /// A low, slowly beating hum for boss fights.
        static AudioClip MakeDrone()
        {
            int rate = 22050, len = rate * 8;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float beat = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t * 0.5f);   // whole cycles per loop
                data[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.12f) * beat * 0.5f;
            }
            var clip = AudioClip.Create("Drone", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Play(string name, float vol = 0.8f, float pitchJitter = 0.06f)
        {
            if (!I) return;
            var c = GameAssets.Clip(name);
            if (!c) return;
            I.fx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            I.fx.PlayOneShot(c, vol);
        }

        public static void Click() => Play("Audio/UI/click_002", 0.6f);
        public static void Error() => Play("Audio/UI/error_004", 0.6f);
        public static void Confirm() => Play("Audio/UI/confirmation_002", 0.7f);
        public static void Reveal() => Play("Audio/UI/maximize_006", 0.45f, 0.15f);
        public static void Boom() => Play("Audio/Impact/impactPlank_medium_000", 1f);
        public static void Bell() => Play("Audio/Impact/impactBell_heavy_001", 0.7f);
        public static void Splash() => Play("Audio/UI/drop_002", 0.8f);
    }

    /// Tiny coroutine tweens, so we don't need a tween library.
    public static class Tween
    {
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        public static IEnumerator Scale(Transform t, Vector3 from, Vector3 to, float dur, bool back = true, float delay = 0f)
        {
            if (delay > 0) { t.localScale = from; yield return new WaitForSeconds(delay); }
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                if (!t) yield break;
                float k = e / dur;
                t.localScale = Vector3.LerpUnclamped(from, to, back ? EaseOutBack(k) : 1f - (1f - k) * (1f - k));
                yield return null;
            }
            if (t) t.localScale = to;
        }

        public static IEnumerator Move(Transform t, Vector3 to, float dur, float hop = 0f)
        {
            Vector3 from = t.position;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                if (!t) yield break;
                float k = Mathf.SmoothStep(0, 1, e / dur);
                t.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * hop;
                yield return null;
            }
            if (t) t.position = to;
        }

        public static IEnumerator SinkAndDestroy(GameObject go, float dur = 0.8f)
        {
            if (!go) yield break;
            var t = go.transform;
            Vector3 p = t.position; Quaternion r = t.rotation;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                if (!t) yield break;
                float k = e / dur;
                t.position = p + Vector3.down * k * 0.8f;
                t.rotation = r * Quaternion.Euler(k * 35f, 0, k * 20f);
                yield return null;
            }
            if (go) Object.Destroy(go);
        }
    }
}
