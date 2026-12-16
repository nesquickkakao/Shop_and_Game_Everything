using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RelaxingGame
{
    public enum SurfaceKind { Meadow, Path, Lake, Mountain }

    /// <summary>Marks the ground pieces of the map (walkable, or a mountain wall).</summary>
    public class GroundSurface : MonoBehaviour { public SurfaceKind Kind; }

    /// <summary>Marks the invisible solid shapes put around trees and rocks.</summary>
    public class PropCollider : MonoBehaviour { }

    /// <summary>
    /// Builds the playable valley from the low-poly forest map you downloaded:
    /// the ground and the mountain ring are made bigger, more trees / rocks / flowers from the same pack fill the
    /// extra space, and the edge of the valley is closed with an invisible fence so nobody can leave the map.
    /// </summary>
    public class GameWorld : MonoBehaviour
    {
        public static GameWorld I { get; private set; }

        public bool Ready { get; private set; }
        public Vector3 StagePoint { get; private set; }
        public Bounds Area { get; private set; }
        public int SafeCellCount => safeCells.Count;
        public int TreeCount, RockCount, SmallCount;
        /// <summary>The border is kept by the walkable-area check (and the mountains); invisible wall boxes are optional.</summary>
        public const bool PhysicalWalls = false;

        struct Probe { public bool ground; public float y; public SurfaceKind kind; public float normalY; public bool prop; }

        bool[,] walk, outside, stageOk;
        float[,] heights;
        int nx, nz;
        float minX, minZ;
        readonly List<Vector2Int> safeCells = new List<Vector2Int>();
        readonly RaycastHit[] buffer = new RaycastHit[24];
        readonly System.Random rng = new System.Random(2024);
        Transform decorParent, propParent, wallParent;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        static string GroupOf(string name)
        {
            if (name.StartsWith("PP_Meadow_Path")) return "path";
            if (name.StartsWith("PP_Meadow")) return "meadow";
            if (name.StartsWith("PP_Lake_Ground")) return "lake";
            if (name.StartsWith("PP_Forest_Mountain")) return "mountain";
            if (name.StartsWith("PP_Tree") || name.StartsWith("PP_Birch_Tree")) return "tree";
            if (name.StartsWith("PP_Rock")) return "rock";
            return "small";
        }

        public IEnumerator Build(Action<string, float> progress = null)
        {
            const float S = Tuning.MapScale;
            void Report(string text, float f) => progress?.Invoke(text, f);

            var prefab = Resources.Load<GameObject>("Models/ForestMap");
            if (prefab == null) { Debug.LogError("The map model Models/ForestMap is missing."); yield break; }

            Report("Loading the map...", 0.02f);
            var root = Instantiate(prefab, transform);
            root.name = "ForestMap";
            root.transform.localPosition = Vector3.zero; root.transform.localRotation = Quaternion.identity; root.transform.localScale = Vector3.one;
            decorParent = new GameObject("Decor").transform; decorParent.SetParent(transform, false);
            propParent = new GameObject("PropColliders").transform; propParent.SetParent(transform, false);
            wallParent = new GameObject("BorderWalls").transform; wallParent.SetParent(transform, false);

            var ground = new List<Transform>();
            var decor = new Dictionary<string, List<Transform>> { ["tree"] = new List<Transform>(), ["rock"] = new List<Transform>(), ["small"] = new List<Transform>() };
            foreach (var t in root.transform.Cast<Transform>().ToList())
            {
                if (t.localPosition.x > 225f || t.localScale.x > 50f || t.GetComponent<Renderer>() == null) { Destroy(t.gameObject); continue; }
                var g = GroupOf(t.name);
                if (g == "tree" || g == "rock" || g == "small") decor[g].Add(t); else ground.Add(t);
            }
            var meadows = ground.Where(t => GroupOf(t.name) == "meadow").Select(t => t.localPosition.y).OrderBy(y => y).ToList();
            float baseY = meadows.Count > 0 ? meadows[meadows.Count / 2] : -29f;

            Report("Making the valley bigger...", 0.08f);
            foreach (var t in ground)
            {
                var p = t.localPosition;
                t.localPosition = new Vector3(p.x * S, (p.y - baseY) * S, p.z * S);
                t.localScale *= S;
            }
            Physics.SyncTransforms();

            int done = 0;
            foreach (var t in ground)
            {
                var mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mc = t.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                var gs = t.gameObject.AddComponent<GroundSurface>();
                gs.Kind = GroupOf(t.name) switch { "path" => SurfaceKind.Path, "lake" => SurfaceKind.Lake, "mountain" => SurfaceKind.Mountain, _ => SurfaceKind.Meadow };
                if (++done % 6 == 0) { Report("Building the ground...", 0.08f + 0.22f * done / ground.Count); yield return null; }
            }
            Physics.SyncTransforms();

            Bounds area = default; bool first = true;
            foreach (var t in ground.Where(g => GroupOf(g.name) != "mountain"))
            {
                var r = t.GetComponent<Renderer>(); if (r == null) continue;
                if (first) { area = r.bounds; first = false; } else area.Encapsulate(r.bounds);
            }
            Area = area;

            Report("Planting the forest...", 0.32f);
            var kept = new Dictionary<string, List<Transform>>();
            foreach (var kv in decor)
            {
                kept[kv.Key] = new List<Transform>();
                foreach (var d in kv.Value)
                {
                    var p = d.localPosition;
                    if (ProbeAt(p.x * S, p.z * S, out var pr) && pr.ground && pr.kind != SurfaceKind.Mountain && pr.normalY > 0.6f)
                    {
                        d.SetParent(decorParent, false);
                        d.position = new Vector3(p.x * S, pr.y, p.z * S);
                        SitOnGround(d, pr.y, kv.Key == "rock" ? 0.15f : 0.05f);
                        kept[kv.Key].Add(d);
                    }
                    else Destroy(d.gameObject);
                }
                yield return null;
            }

            Report("Adding more trees and flowers...", 0.45f);
            var stage = new Vector2(0, 0);
            var treeSpots = new List<Vector2>(kept["tree"].Select(t => new Vector2(t.position.x, t.position.z)));
            var rockSpots = new List<Vector2>(kept["rock"].Select(t => new Vector2(t.position.x, t.position.z)));
            var density = new Dictionary<string, float> { ["tree"] = 0.80f, ["rock"] = 0.80f, ["small"] = 0.45f };
            foreach (var key in new[] { "tree", "rock", "small" })
            {
                int original = decor[key].Count;
                int want = Mathf.RoundToInt(original * S * S * density[key]) - kept[key].Count;
                if (kept[key].Count == 0 || want <= 0) continue;
                int made = 0, attempts = 0;
                float spacing = key == "tree" ? 9f : key == "rock" ? 8f : 0f;
                while (made < want && attempts < want * 12)
                {
                    attempts++;
                    float x = Mathf.Lerp(Area.min.x, Area.max.x, (float)rng.NextDouble());
                    float z = Mathf.Lerp(Area.min.z, Area.max.z, (float)rng.NextDouble());
                    if (!ProbeAt(x, z, out var pr) || !pr.ground || pr.kind != SurfaceKind.Meadow || pr.normalY < 0.88f) continue;
                    if (key != "small" && new Vector2(x, z).magnitude < 18f) continue;
                    if (spacing > 0)
                    {
                        var spots = key == "tree" ? treeSpots : rockSpots; bool tooClose = false;
                        foreach (var s in spots) if ((s.x - x) * (s.x - x) + (s.y - z) * (s.y - z) < spacing * spacing) { tooClose = true; break; }
                        if (tooClose) continue;
                        spots.Add(new Vector2(x, z));
                    }
                    var src = kept[key][rng.Next(kept[key].Count)];
                    var copy = Instantiate(src, decorParent);
                    copy.name = src.name + "_x";
                    copy.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                    copy.localScale = src.localScale * Mathf.Lerp(0.85f, 1.2f, (float)rng.NextDouble());
                    copy.position = new Vector3(x, pr.y, z);
                    SitOnGround(copy, pr.y, key == "rock" ? 0.15f : 0.05f);
                    kept[key].Add(copy);
                    made++;
                    if (made % 150 == 0) { Report("Adding more trees and flowers...", 0.45f + 0.2f * made / Mathf.Max(1, want)); yield return null; }
                }
            }
            TreeCount = kept["tree"].Count; RockCount = kept["rock"].Count; SmallCount = kept["small"].Count;

            foreach (var r in decorParent.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;

            Report("Placing trunks and boulders...", 0.7f);
            foreach (var t in kept["tree"])
            {
                var go = new GameObject("TreeCollider"); go.transform.SetParent(propParent, false); go.transform.position = t.position;
                var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.8f; cc.height = 10f; cc.center = new Vector3(0, 5f, 0);
                go.AddComponent<PropCollider>();
            }
            foreach (var t in kept["rock"])
            {
                var r = t.GetComponent<Renderer>(); if (r == null) continue;
                var go = new GameObject("RockCollider"); go.transform.SetParent(propParent, false); go.transform.position = r.bounds.center;
                var sc = go.AddComponent<SphereCollider>(); sc.radius = Mathf.Max(0.8f, Mathf.Min(r.bounds.size.x, r.bounds.size.z) * 0.32f);
                go.AddComponent<PropCollider>();
            }
            Physics.SyncTransforms();
            yield return null;

            Report("Closing the borders...", 0.78f);
            yield return BuildGrid();
            if (PhysicalWalls) BuildWalls();
            FindStage();
            Report("Ready", 1f);
            Ready = true;
        }

        float ProbeY(Vector3 p) => ProbeAt(p.x, p.z, out var pr) && pr.ground ? pr.y : p.y;

        bool ProbeAt(float x, float z, out Probe result)
        {
            result = default;
            int n = Physics.RaycastNonAlloc(new Vector3(x, 600f, z), Vector3.down, buffer, 1200f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                var h = buffer[i];
                if (h.collider.GetComponent<PropCollider>() != null) { result.prop = true; continue; }
                var gs = h.collider.GetComponent<GroundSurface>();
                if (gs == null || h.point.y <= best) continue;
                best = h.point.y; result.ground = true; result.y = h.point.y; result.kind = gs.Kind; result.normalY = h.normal.y;
            }
            return true;
        }

        IEnumerator BuildGrid()
        {
            minX = Area.min.x; minZ = Area.min.z;
            nx = Mathf.CeilToInt(Area.size.x / Tuning.GridCell) + 1; nz = Mathf.CeilToInt(Area.size.z / Tuning.GridCell) + 1;
            var raw = new bool[nx, nz]; var prop = new bool[nx, nz]; heights = new float[nx, nz]; walk = new bool[nx, nz]; outside = new bool[nx, nz]; stageOk = new bool[nx, nz];
            for (int ix = 0; ix < nx; ix++)
            {
                for (int iz = 0; iz < nz; iz++)
                {
                    ProbeAt(minX + (ix + 0.5f) * Tuning.GridCell, minZ + (iz + 0.5f) * Tuning.GridCell, out var pr);
                    heights[ix, iz] = pr.y;
                    raw[ix, iz] = pr.ground && pr.kind != SurfaceKind.Mountain && pr.normalY > 0.72f;
                    prop[ix, iz] = pr.prop;
                }
                if (ix % 40 == 0) yield return null;
            }
            safeCells.Clear();
            for (int ix = 1; ix < nx - 1; ix++)
                for (int iz = 1; iz < nz - 1; iz++)
                    if (raw[ix, iz] && raw[ix - 1, iz] && raw[ix + 1, iz] && raw[ix, iz - 1] && raw[ix, iz + 1])
                    {
                        walk[ix, iz] = true; stageOk[ix, iz] = !prop[ix, iz];
                        if (!prop[ix, iz] && !prop[ix - 1, iz] && !prop[ix + 1, iz] && !prop[ix, iz - 1] && !prop[ix, iz + 1]) safeCells.Add(new Vector2Int(ix, iz));
                    }
            var queue = new Queue<Vector2Int>();
            void Seed(int x, int z) { if (!walk[x, z] && !outside[x, z]) { outside[x, z] = true; queue.Enqueue(new Vector2Int(x, z)); } }
            for (int ix = 0; ix < nx; ix++) { Seed(ix, 0); Seed(ix, nz - 1); }
            for (int iz = 0; iz < nz; iz++) { Seed(0, iz); Seed(nx - 1, iz); }
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c.x > 0) Seed(c.x - 1, c.y); if (c.x < nx - 1) Seed(c.x + 1, c.y);
                if (c.y > 0) Seed(c.x, c.y - 1); if (c.y < nz - 1) Seed(c.x, c.y + 1);
            }
        }

        void BuildWalls()
        {
            const float height = 140f, thick = 1.2f, cell = Tuning.GridCell;
            void Box(Vector3 center, Vector3 size)
            {
                var go = new GameObject("Wall"); go.transform.SetParent(wallParent, false); go.transform.position = center;
                go.AddComponent<BoxCollider>().size = size;
            }
            for (int dir = -1; dir <= 1; dir += 2)
                for (int iz = 0; iz < nz; iz++)
                {
                    int runStart = -1;
                    for (int ix = 0; ix <= nx; ix++)
                    {
                        bool edge = ix < nx && walk[ix, iz] && (iz + dir < 0 || iz + dir >= nz || !walk[ix, iz + dir]);
                        if (edge && runStart < 0) runStart = ix;
                        if (!edge && runStart >= 0)
                        {
                            float x0 = minX + runStart * cell, x1 = minX + ix * cell;
                            float z = minZ + (iz + 0.5f + dir * 0.5f) * cell + dir * thick * 0.5f;
                            Box(new Vector3((x0 + x1) * 0.5f, 20f, z), new Vector3(x1 - x0 + thick, height, thick));
                            runStart = -1;
                        }
                    }
                }
            for (int dir = -1; dir <= 1; dir += 2)
                for (int ix = 0; ix < nx; ix++)
                {
                    int runStart = -1;
                    for (int iz = 0; iz <= nz; iz++)
                    {
                        bool edge = iz < nz && walk[ix, iz] && (ix + dir < 0 || ix + dir >= nx || !walk[ix + dir, iz]);
                        if (edge && runStart < 0) runStart = iz;
                        if (!edge && runStart >= 0)
                        {
                            float z0 = minZ + runStart * cell, z1 = minZ + iz * cell;
                            float x = minX + (ix + 0.5f + dir * 0.5f) * cell + dir * thick * 0.5f;
                            Box(new Vector3(x, 20f, (z0 + z1) * 0.5f), new Vector3(thick, height, z1 - z0 + thick));
                            runStart = -1;
                        }
                    }
                }
        }

        void FindStage()
        {
            Vector3 best = Vector3.zero; float bestScore = float.MinValue;
            foreach (var c in safeCells)
            {
                var p = CellCenter(c.x, c.y);
                if (p.magnitude > 90f) continue;
                int open = 0, total = 0; float minH = float.MaxValue, maxH = float.MinValue;
                for (int dx = -7; dx <= 7; dx += 2)
                    for (int dz = -7; dz <= 7; dz += 2)
                    {
                        int ix = c.x + dx, iz = c.y + dz; total++;
                        if (ix < 0 || iz < 0 || ix >= nx || iz >= nz || !stageOk[ix, iz]) continue;
                        open++; minH = Mathf.Min(minH, heights[ix, iz]); maxH = Mathf.Max(maxH, heights[ix, iz]);
                    }
                float score = open * 10f - (maxH - minH) * 6f - p.magnitude * 0.15f;
                if (open == total && score > bestScore) { bestScore = score; best = p; }
            }
            if (bestScore == float.MinValue && safeCells.Count > 0) best = CellCenter(safeCells[safeCells.Count / 2].x, safeCells[safeCells.Count / 2].y);
            StagePoint = best;
        }

        Vector3 CellCenter(int ix, int iz) => new Vector3(minX + (ix + 0.5f) * Tuning.GridCell, heights[ix, iz], minZ + (iz + 0.5f) * Tuning.GridCell);

        /// <summary>True when an animal may stand here (inside the valley, away from cliffs and the fence).</summary>
        public bool IsWalkable(Vector3 p)
        {
            if (walk == null) return true;
            int ix = Mathf.FloorToInt((p.x - minX) / Tuning.GridCell), iz = Mathf.FloorToInt((p.z - minZ) / Tuning.GridCell);
            return ix >= 0 && iz >= 0 && ix < nx && iz < nz && walk[ix, iz];
        }

        /// <summary>True when this point belongs to the real edge of the map (not just a rock or a steep hill in the way).</summary>
        public bool IsEdge(Vector3 p)
        {
            if (outside == null) return false;
            int ix = Mathf.FloorToInt((p.x - minX) / Tuning.GridCell), iz = Mathf.FloorToInt((p.z - minZ) / Tuning.GridCell);
            if (ix < 0 || iz < 0 || ix >= nx || iz >= nz) return true;
            return outside[ix, iz];
        }

        /// <summary>Moves a tree, rock or flower so its lowest point rests on the ground (the models' pivots are not at their feet).</summary>
        static void SitOnGround(Transform t, float groundY, float sink)
        {
            var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            float low = float.MaxValue; foreach (var r in rs) low = Mathf.Min(low, r.bounds.min.y);
            t.position += Vector3.up * (groundY - sink - low);
        }

        public float GroundY(float x, float z, float fallback = 0f)
            => ProbeAt(x, z, out var pr) && pr.ground ? pr.y : fallback;

        /// <summary>A random place inside the border, optionally within a distance range of a point.</summary>
        public Vector3 RandomPoint(Vector3? near = null, float minDist = 0f, float maxDist = float.MaxValue, System.Random random = null)
        {
            random ??= rng;
            if (safeCells.Count == 0) return Vector3.zero;
            for (int i = 0; i < 400; i++)
            {
                var c = safeCells[random.Next(safeCells.Count)];
                var p = CellCenter(c.x, c.y);
                if (near.HasValue)
                {
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(near.Value.x, near.Value.z));
                    if (d < minDist || d > maxDist) continue;
                }
                return p;
            }
            var any = safeCells[random.Next(safeCells.Count)];
            return CellCenter(any.x, any.y);
        }

        /// <summary>The closest walkable point to p (used to pull an animal back inside).</summary>
        public Vector3 ClosestWalkable(Vector3 p)
        {
            if (IsWalkable(p)) return p;
            Vector3 best = p; float bestD = float.MaxValue;
            foreach (var c in safeCells)
            {
                var q = CellCenter(c.x, c.y); float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                if (d < bestD) { bestD = d; best = q; }
            }
            return best;
        }
    }
}
