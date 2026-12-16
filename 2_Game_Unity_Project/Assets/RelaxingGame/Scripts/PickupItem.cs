using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RelaxingGame
{
    /// <summary>A piece of food lying in the valley. Walk over it to pick it up.</summary>
    public class PickupItem : MonoBehaviour
    {
        public static readonly List<PickupItem> All = new List<PickupItem>();
        public const float PickupRadius = 3.2f;

        public ItemKind Kind { get; private set; }
        /// <summary>A dropped item cannot be picked up again before this time.</summary>
        public float IgnoreUntil;
        float baseY, seed;
        Transform shape;

        static Material baseMaterial;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        static Material Mat(Color c)
        {
            if (cache.TryGetValue(c, out var m) && m != null) return m;
            baseMaterial ??= Resources.Load<Material>("Materials/ItemLit");
            if (baseMaterial == null && GraphicsSettings.currentRenderPipeline != null) baseMaterial = GraphicsSettings.currentRenderPipeline.defaultMaterial;
            m = new Material(baseMaterial); m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            cache[c] = m; return m;
        }

        static Transform Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Mat(c); r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        public static PickupItem Spawn(ItemKind kind, Vector3 position, Transform parent = null)
        {
            var go = new GameObject("Item_" + kind);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var p = go.AddComponent<PickupItem>(); p.Setup(kind);
            return p;
        }

        void Setup(ItemKind kind)
        {
            Kind = kind; baseY = transform.position.y; seed = Random.value * 10f;
            shape = new GameObject("Shape").transform; shape.SetParent(transform, false); shape.localPosition = Vector3.up * 0.8f;
            var green = new Color(0.30f, 0.65f, 0.25f);
            switch (kind)
            {
                case ItemKind.Berries:
                    foreach (var o in new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0.1f, 0.2f), new Vector3(0, 0.5f, -0.3f) })
                        Prim(PrimitiveType.Sphere, shape, o, Vector3.one * 0.85f, ItemDef.Get(kind).Color);
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0, 1.0f, 0), new Vector3(0.9f, 0.18f, 0.5f), green, new Vector3(0, 30, 10));
                    break;
                case ItemKind.Carrot:
                    Prim(PrimitiveType.Capsule, shape, Vector3.zero, new Vector3(0.65f, 1.1f, 0.65f), ItemDef.Get(kind).Color, new Vector3(0, 0, 70));
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0.95f, 0.35f, 0), new Vector3(0.5f, 0.5f, 0.5f), green);
                    Prim(PrimitiveType.Sphere, shape, new Vector3(1.15f, 0.55f, 0.15f), new Vector3(0.35f, 0.35f, 0.35f), green);
                    break;
                case ItemKind.Meat:
                    Prim(PrimitiveType.Sphere, shape, Vector3.zero, new Vector3(1.5f, 1.0f, 1.0f), ItemDef.Get(kind).Color);
                    Prim(PrimitiveType.Cylinder, shape, new Vector3(1.0f, 0.3f, 0), new Vector3(0.28f, 0.7f, 0.28f), new Color(0.95f, 0.92f, 0.85f), new Vector3(0, 0, 70));
                    Prim(PrimitiveType.Sphere, shape, new Vector3(1.65f, 0.55f, 0), Vector3.one * 0.45f, new Color(0.95f, 0.92f, 0.85f));
                    break;
                case ItemKind.Honey:
                    Prim(PrimitiveType.Cylinder, shape, Vector3.zero, new Vector3(1.2f, 0.7f, 1.2f), ItemDef.Get(kind).Color);
                    Prim(PrimitiveType.Cylinder, shape, new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.12f, 1.3f), new Color(0.45f, 0.28f, 0.12f));
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0.62f, 0.55f, 0), new Vector3(0.28f, 0.5f, 0.28f), ItemDef.Get(kind).Color);
                    break;
                case ItemKind.SpeedPotion: case ItemKind.VitalityPotion: case ItemKind.StrengthPotion: case ItemKind.EndurancePotion:
                    var liquid = ItemDef.Get(kind).Color;
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0, -0.1f, 0), new Vector3(1.2f, 1.1f, 1.2f), liquid);
                    Prim(PrimitiveType.Cylinder, shape, new Vector3(0, 0.62f, 0), new Vector3(0.38f, 0.30f, 0.38f), new Color(0.85f, 0.92f, 0.95f));
                    Prim(PrimitiveType.Cylinder, shape, new Vector3(0, 0.98f, 0), new Vector3(0.30f, 0.12f, 0.30f), new Color(0.55f, 0.36f, 0.20f));
                    break;
                default:
                    Prim(PrimitiveType.Cylinder, shape, new Vector3(0, -0.2f, 0), new Vector3(0.5f, 0.6f, 0.5f), new Color(0.96f, 0.92f, 0.82f));
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0, 0.55f, 0), new Vector3(1.5f, 0.85f, 1.5f), ItemDef.Get(kind).Color);
                    Prim(PrimitiveType.Sphere, shape, new Vector3(0.3f, 0.95f, 0.2f), new Vector3(0.28f, 0.1f, 0.28f), Color.white);
                    break;
            }
            var ring = Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.12f, 0), new Vector3(2.8f, 0.02f, 2.8f), new Color(1f, 0.95f, 0.65f, 1f));
            ring.GetComponent<Renderer>().sharedMaterial = Mat(Color.Lerp(ItemDef.Get(kind).Color, Color.white, 0.6f));
            All.Add(this);
        }

        void OnDestroy() { All.Remove(this); }

        void Update()
        {
            float t = Time.time + seed;
            shape.localPosition = new Vector3(0, 0.8f + Mathf.Sin(t * 2f) * 0.1f, 0);
            shape.localRotation = Quaternion.Euler(0, t * 55f, 0);
        }
    }
}
