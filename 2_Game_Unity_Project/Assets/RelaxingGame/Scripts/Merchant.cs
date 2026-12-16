using UnityEngine;
using UnityEngine.UI;

namespace RelaxingGame
{
    /// <summary>
    /// The travelling fox merchant. He turns up somewhere in the valley when night falls, sells food and potions
    /// for points, and packs up when the sun rises. He stands still, looks at you when you come close, and has a warm lantern glow
    /// so he can be found in the dark.
    /// </summary>
    public class Merchant : MonoBehaviour
    {
        public const float TalkRange = 7f;
        public const float Height = 4.6f;
        /// <summary>If the fox looks the wrong way, change this (degrees).</summary>
        const float ModelYaw = 0f;

        Transform visual, label;
        Light glow;
        float appear;
        bool leaving;
        float breathSeed;

        public bool Leaving => leaving;

        public static Merchant Spawn(Vector3 position, Transform parent)
        {
            var go = new GameObject("FoxMerchant");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var m = go.AddComponent<Merchant>(); m.Setup();
            return m;
        }

        void Setup()
        {
            breathSeed = Random.value * 10f;
            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);

            var prefab = Resources.Load<GameObject>("Models/Fox");
            if (prefab != null)
            {
                var model = Instantiate(prefab, visual).transform; model.localPosition = Vector3.zero; model.localRotation = Quaternion.Euler(0, ModelYaw, 0); model.localScale = Vector3.one;
                var rs = model.GetComponentsInChildren<Renderer>();
                Bounds b = default; bool first = true;
                foreach (var r in rs) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (!first)
                {
                    float scale = Height / Mathf.Max(0.01f, b.size.y);
                    model.localScale = Vector3.one * scale;
                    var off = b.center - transform.position; float bottom = b.min.y - transform.position.y;
                    model.localPosition = new Vector3(-off.x, -bottom, -off.z) * scale;
                }
                var tex = Resources.Load<Texture2D>("Models/Fox_BaseColor");
                foreach (var r in rs)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    foreach (var m in r.materials)
                    {
                        if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                    }
                }
            }

            var cap = gameObject.AddComponent<CapsuleCollider>(); cap.radius = 1.1f; cap.height = Height; cap.center = new Vector3(0, Height * 0.5f, 0);

            var lg = new GameObject("Glow"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, Height + 1.5f, 0);
            glow = lg.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 26f; glow.intensity = 3.2f; glow.color = new Color(1f, 0.78f, 0.42f); glow.shadows = LightShadows.None;

            var canvasGo = new GameObject("Name", typeof(RectTransform)); canvasGo.transform.SetParent(transform, false); label = canvasGo.transform;
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 20;
            var rt = (RectTransform)canvasGo.transform; rt.sizeDelta = new Vector2(420, 70); rt.localScale = Vector3.one * 0.022f; rt.localPosition = new Vector3(0, Height + 0.9f, 0);
            var text = Ui.Label(canvasGo.transform, "Fox  -  Merchant", 36, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(text.rectTransform);
            var sh = text.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.85f); sh.effectDistance = new Vector2(2, -2);

            visual.localScale = Vector3.zero;
        }

        /// <summary>Pack up and disappear.</summary>
        public void Leave() { leaving = true; }

        void Update()
        {
            appear = Mathf.MoveTowards(appear, leaving ? 0f : 1f, Time.unscaledDeltaTime / 0.7f);
            float s = Mathf.SmoothStep(0f, 1f, appear);
            float breath = 1f + Mathf.Sin((Time.time + breathSeed) * 2f) * 0.012f;
            visual.localScale = new Vector3(s, s * breath, s);
            if (glow != null) glow.intensity = 3.2f * s * (0.92f + 0.08f * Mathf.Sin(Time.time * 7f + breathSeed));
            if (leaving && appear <= 0.001f) { Destroy(gameObject); return; }

            var player = GameManager.I != null ? GameManager.I.Player : null;
            if (player != null && player.Alive)
            {
                var d = player.transform.position - transform.position; d.y = 0;
                if (d.magnitude < 28f && d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d, Vector3.up), 140f * Time.unscaledDeltaTime);
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || label == null) return;
            label.rotation = cam.transform.rotation;
            label.gameObject.SetActive(!leaving && (cam.transform.position - transform.position).sqrMagnitude < 70f * 70f);
        }

        void OnDestroy() { if (GameManager.I != null && GameManager.I.CurrentMerchant == this) {  } }
    }
}
