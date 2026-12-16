using UnityEngine;
using UnityEngine.Rendering;

namespace RelaxingGame
{
    /// <summary>
    /// The sky clock: 1.5 minutes of day, then 1.5 minutes of night, over and over.
    /// The sun crosses the sky during the day; at night the same light becomes a dim blue moon.
    /// Sky colour, fog, ambient light and the glow of the player's own lantern all follow the time.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public const float DaySeconds = 90f;
        public const float NightSeconds = 90f;
        public const float CycleSeconds = DaySeconds + NightSeconds;

        /// <summary>Seconds into the cycle: 0 = sunrise, 90 = sunset, 180 = sunrise again.</summary>
        public float Time01 { get; private set; }
        public bool IsNight => Time01 >= DaySeconds;
        /// <summary>0 = deep night, 1 = full day (smooth, so dusk and dawn fade).</summary>
        public float Daylight { get; private set; } = 1f;
        public float SecondsLeftInPhase => IsNight ? CycleSeconds - Time01 : DaySeconds - Time01;
        public int DaysPassed { get; private set; }
        /// <summary>Raised when the sun sets (a night begins) and when the sun rises (the night is over).</summary>
        public event System.Action NightStarted, NightEnded;

        Light sun, lantern;
        Material sky;
        bool ready;
        float nextEnvUpdate;

        static readonly Color SunWhite = new Color(1f, 0.95f, 0.84f), SunWarm = new Color(1f, 0.56f, 0.30f), Moon = new Color(0.50f, 0.62f, 1f);
        static readonly Color FogDay = new Color(0.80f, 0.89f, 0.96f), FogNight = new Color(0.05f, 0.07f, 0.13f);
        static readonly Color TintDay = new Color(0.46f, 0.64f, 0.88f), TintNight = new Color(0.10f, 0.14f, 0.30f);

        public void Init(Light sunLight, Material skyMaterial)
        {
            sun = sunLight; sky = skyMaterial; ready = true;
            var go = new GameObject("Lantern"); go.transform.SetParent(transform, false);
            lantern = go.AddComponent<Light>(); lantern.type = LightType.Point; lantern.range = 22f; lantern.color = new Color(1f, 0.82f, 0.55f);
            lantern.shadows = LightShadows.None; lantern.intensity = 0f;
            SetTime(12f);
        }

        public void FollowWithLantern(Transform target)
        {
            if (lantern == null) return;
            lantern.transform.SetParent(target, false); lantern.transform.localPosition = new Vector3(0, 3.2f, 0);
        }

        public void ReleaseLantern() { if (lantern != null) lantern.transform.SetParent(transform, false); }

        /// <summary>Jump to a time of the cycle (used when a game starts and by the tests).</summary>
        public void SetTime(float seconds)
        {
            Time01 = Mathf.Repeat(seconds, CycleSeconds);
            Apply(true);
        }

        public void Advance(float dt)
        {
            if (!ready) return;
            bool wasNight = IsNight;
            Time01 += dt;
            if (Time01 >= CycleSeconds) { Time01 -= CycleSeconds; DaysPassed++; }
            Apply(false);
            if (!wasNight && IsNight) NightStarted?.Invoke();
            else if (wasNight && !IsNight) NightEnded?.Invoke();
        }

        void Apply(bool forceEnvironment)
        {
            if (!ready || sun == null) return;
            float s = Mathf.Sin(Time01 / CycleSeconds * Mathf.PI * 2f);
            Daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.42f, s));

            float phase = IsNight ? (Time01 - DaySeconds) / NightSeconds : Time01 / DaySeconds;
            float pitch = Mathf.Max(9f, Mathf.Abs(s) * 62f);
            sun.transform.rotation = Quaternion.Euler(pitch, Mathf.Lerp(-75f, 75f, phase), 0f);

            float low = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.45f, Mathf.Abs(s)));
            var dayColor = Color.Lerp(SunWhite, SunWarm, s > -0.2f ? low : 0f);
            sun.color = Color.Lerp(Moon, dayColor, Daylight);
            sun.intensity = Mathf.Lerp(0.30f, 1.25f, Daylight);
            sun.shadowStrength = Mathf.Lerp(0.45f, 0.75f, Daylight);

            RenderSettings.fogColor = Color.Lerp(FogNight, FogDay, Daylight);
            RenderSettings.fogDensity = Mathf.Lerp(0.0011f, 0.00055f, Daylight);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.42f, 1.1f, Daylight);

            if (sky != null)
            {
                sky.SetFloat("_Exposure", Mathf.Lerp(0.22f, 1.25f, Daylight));
                sky.SetColor("_SkyTint", Color.Lerp(TintNight, TintDay, Daylight));
                sky.SetFloat("_SunSize", Mathf.Lerp(0.06f, 0.04f, Daylight));
            }

            if (lantern != null) lantern.intensity = Mathf.Lerp(2.6f, 0f, Mathf.Clamp01(Daylight * 1.4f));

            if (forceEnvironment || Time.unscaledTime >= nextEnvUpdate) { DynamicGI.UpdateEnvironment(); nextEnvUpdate = Time.unscaledTime + 0.4f; }
        }

        /// <summary>For the HUD: "Day  1:12" and a colour.</summary>
        public string ClockText()
        {
            int left = Mathf.CeilToInt(SecondsLeftInPhase);
            return (IsNight ? "Night  " : "Day  ") + (left / 60) + ":" + (left % 60).ToString("00");
        }
    }
}
