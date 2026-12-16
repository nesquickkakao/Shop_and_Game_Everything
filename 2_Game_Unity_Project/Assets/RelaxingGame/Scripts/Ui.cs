using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RelaxingGame
{
    /// <summary>Small helpers that build the game's menus from code (rounded panels, buttons, text fields).</summary>
    public static class Ui
    {
        public static readonly Color Cream = new Color(0.97f, 0.94f, 0.87f);
        public static readonly Color Muted = new Color(0.72f, 0.78f, 0.70f);
        public static readonly Color Panel = new Color(0.07f, 0.14f, 0.11f, 0.90f);
        public static readonly Color PanelLight = new Color(0.14f, 0.25f, 0.19f, 0.95f);
        public static readonly Color Accent = new Color(0.93f, 0.55f, 0.30f);
        public static readonly Color Leaf = new Color(0.45f, 0.75f, 0.40f);
        public static readonly Color Bad = new Color(0.92f, 0.35f, 0.30f);
        public static readonly Color Gold = new Color(0.97f, 0.78f, 0.28f);

        static Font font;
        static Sprite rounded;

        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>A 9-sliced rounded rectangle, so panels and buttons get soft corners at any size.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 64; const float radius = 22f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius), 0f);
                        float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius), 0f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
                    }
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                return rounded;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }

        /// <summary>Puts a rectangle at an anchor point of its parent with a fixed size.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        public static Image Box(Transform parent, string name, Color color, bool round = true)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color;
            if (round) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, UnityAction onClick, int fontSize = 28)
        {
            var img = Box(parent, "Button_" + label, color);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f); colors.pressedColor = new Color(0.8f, 0.8f, 0.8f); colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = colors;
            var t = Label(img.transform, label, fontSize, new Color(0.10f, 0.12f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static InputField Field(Transform parent, string placeholder, bool password)
        {
            var img = Box(parent, "Field_" + placeholder, new Color(0.03f, 0.07f, 0.05f, 0.85f));
            var input = img.gameObject.AddComponent<InputField>(); input.targetGraphic = img;
            var text = Label(img.transform, "", 28, Cream, TextAnchor.MiddleLeft); Stretch(text.rectTransform, 20, 4, 20, 4); text.supportRichText = false;
            var ph = Label(img.transform, placeholder, 28, new Color(0.6f, 0.68f, 0.6f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Italic); Stretch(ph.rectTransform, 20, 4, 20, 4);
            input.textComponent = text; input.placeholder = ph; input.caretColor = Cream; input.selectionColor = new Color(0.9f, 0.55f, 0.3f, 0.5f);
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine; input.characterLimit = 40;
            return input;
        }

        /// <summary>A flat bar (background + a fill that is shrunk by setting Fraction).</summary>
        public static Image Bar(Transform parent, Color fill, Color back, out Image background)
        {
            background = Box(parent, "BarBack", back);
            var f = Box(background.transform, "BarFill", fill);
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = new Vector2(3, 3); f.rectTransform.offsetMax = new Vector2(-3, -3);
            f.type = Image.Type.Simple; f.sprite = null;
            return f;
        }

        public static void SetFraction(Image fill, float fraction)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }
    }

    /// <summary>A number or word that floats up from an animal and fades ("-12").</summary>
    public class FloatingText : MonoBehaviour
    {
        float age; Text text; Vector3 start;
        const float Life = 1.1f;

        public static void Spawn(Vector3 position, string message, Color color)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = position;
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 50;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(300, 80); rt.localScale = Vector3.one * 0.03f;
            var ft = go.AddComponent<FloatingText>();
            ft.text = Ui.Label(go.transform, message, 56, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Stretch(ft.text.rectTransform);
            var shadow = ft.text.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, 0.7f); shadow.effectDistance = new Vector2(3, -3);
            ft.start = position;
        }

        void Update()
        {
            age += Time.deltaTime;
            transform.position = start + Vector3.up * (age * 3.2f);
            var cam = Camera.main; if (cam != null) transform.rotation = cam.transform.rotation;
            var c = text.color; c.a = Mathf.Clamp01(1f - (age - 0.5f) / (Life - 0.5f)); text.color = c;
            if (age >= Life) Destroy(gameObject);
        }
    }
}
