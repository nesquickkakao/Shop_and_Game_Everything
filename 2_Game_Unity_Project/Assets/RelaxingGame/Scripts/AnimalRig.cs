using System.Collections.Generic;
using UnityEngine;

namespace RelaxingGame
{
    /// <summary>
    /// A skeleton for an animal model (which came without one) plus the player that moves it with the walking, running and
    /// punching animations. The skeleton is built once per kind of animal: the model's loose parts are turned into skinned meshes
    /// whose vertices follow the nearest bones (head, spine, hips, arms and legs).
    /// </summary>
    public class AnimalRig : MonoBehaviour
    {

        /// <summary>Where the joints are, as fractions of the animal's height (measured on the models).</summary>
        struct Shape { public float crotch, knee, neck, shoulder, hand, armInner, zBody, zHead; }

        static Shape ShapeOf(AnimalKind kind)
        {
            switch (kind)
            {
                case AnimalKind.Wolf: return new Shape { crotch = 0.20f, knee = 0.10f, neck = 0.56f, shoulder = 0.50f, hand = 0.27f, armInner = 0.17f, zBody = 0.05f, zHead = 0.05f };
                case AnimalKind.Bear: return new Shape { crotch = 0.20f, knee = 0.10f, neck = 0.51f, shoulder = 0.47f, hand = 0.24f, armInner = 0.19f, zBody = -0.03f, zHead = 0.02f };
                default:              return new Shape { crotch = 0.12f, knee = 0.06f, neck = 0.40f, shoulder = 0.34f, hand = 0.27f, armInner = 0.17f, zBody = 0.00f, zHead = 0.00f };
            }
        }

        static readonly Dictionary<AnimalKind, GameObject> templates = new Dictionary<AnimalKind, GameObject>();
        static Transform templateHolder;

        /// <summary>The ready rigged model of an animal (inactive; copy it with Instantiate). Null when the model or the animations are missing.</summary>
        public static GameObject GetTemplate(AnimalKind kind)
        {
            if (templates.TryGetValue(kind, out var t) && t != null) return t;
            if (MotionData.Load() == null) return null;
            t = Build(kind);
            if (t != null) templates[kind] = t;
            return t;
        }

        static Transform NewBone(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = position; go.transform.rotation = Quaternion.identity;
            return go.transform;
        }

        static GameObject Build(AnimalKind kind)
        {
            var def = AnimalDef.Get(kind);
            var prefab = Resources.Load<GameObject>(def.Resource);
            if (prefab == null) return null;
            var motion = MotionData.Load();

            if (templateHolder == null)
            {
                var holder = new GameObject("RigTemplates"); holder.SetActive(false); if (Application.isPlaying) Object.DontDestroyOnLoad(holder); templateHolder = holder.transform;
            }

            var src = Object.Instantiate(prefab); src.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); src.transform.localScale = Vector3.one;
            var parts = new List<MeshRenderer>(src.GetComponentsInChildren<MeshRenderer>());
            Bounds all = default; bool first = true;
            foreach (var r in parts) { if (first) { all = r.bounds; first = false; } else all.Encapsulate(r.bounds); }
            float h = Mathf.Max(0.001f, all.size.y);
            var origin = new Vector3(all.center.x, all.min.y, all.center.z);

            var s = ShapeOf(kind);
            var root = new GameObject(kind + "Rig"); root.transform.SetParent(templateHolder, false);
            float left = motion.leftSign;

            var bones = new Transform[MotionData.BoneCount];
            float zb = s.zBody, hipY = s.crotch + 0.03f, armX = s.armInner + 0.02f, midArm = (s.shoulder + s.hand) * 0.5f, legX = 0.085f;
            bones[(int)RigBone.Hips] = NewBone("Hips", root.transform, new Vector3(0, hipY, zb));
            bones[(int)RigBone.Spine] = NewBone("Spine", bones[(int)RigBone.Hips], new Vector3(0, s.crotch + 0.14f, zb));
            bones[(int)RigBone.Head] = NewBone("Head", bones[(int)RigBone.Spine], new Vector3(0, s.neck, s.zHead));
            bones[(int)RigBone.LeftArm] = NewBone("LeftArm", bones[(int)RigBone.Spine], new Vector3(left * armX, s.shoulder, zb));
            bones[(int)RigBone.LeftForeArm] = NewBone("LeftForeArm", bones[(int)RigBone.LeftArm], new Vector3(left * (armX + 0.015f), midArm, zb));
            bones[(int)RigBone.RightArm] = NewBone("RightArm", bones[(int)RigBone.Spine], new Vector3(-left * armX, s.shoulder, zb));
            bones[(int)RigBone.RightForeArm] = NewBone("RightForeArm", bones[(int)RigBone.RightArm], new Vector3(-left * (armX + 0.015f), midArm, zb));
            bones[(int)RigBone.LeftThigh] = NewBone("LeftThigh", bones[(int)RigBone.Hips], new Vector3(left * legX, s.crotch + 0.02f, zb));
            bones[(int)RigBone.LeftShin] = NewBone("LeftShin", bones[(int)RigBone.LeftThigh], new Vector3(left * legX, s.knee, zb));
            bones[(int)RigBone.RightThigh] = NewBone("RightThigh", bones[(int)RigBone.Hips], new Vector3(-left * legX, s.crotch + 0.02f, zb));
            bones[(int)RigBone.RightShin] = NewBone("RightShin", bones[(int)RigBone.RightThigh], new Vector3(-left * legX, s.knee, zb));

            var bindPoses = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bindPoses[i] = bones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;

            foreach (var part in parts)
            {
                var mf = part.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var src0 = mf.sharedMesh; var m = part.transform.localToWorldMatrix; var mInvT = m.inverse.transpose;
                bool mirrored = Vector3.Dot(Vector3.Cross(m.GetColumn(0), m.GetColumn(1)), m.GetColumn(2)) < 0f;

                var vs = src0.vertices; var ns = src0.normals; int count = vs.Length;
                var verts = new Vector3[count]; var norms = new Vector3[count]; var weights = new BoneWeight[count];
                for (int i = 0; i < count; i++)
                {
                    var p = (m.MultiplyPoint3x4(vs[i]) - origin) / h;
                    verts[i] = p;
                    norms[i] = ns.Length == count ? mInvT.MultiplyVector(ns[i]).normalized : Vector3.up;
                    weights[i] = Weigh(p, s, left);
                }
                var mesh = new Mesh { name = part.name + "_" + kind };
                if (count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts); mesh.SetNormals(norms);
                for (int ch = 0; ch < 2; ch++) { var uv = new List<Vector2>(); src0.GetUVs(ch, uv); if (uv.Count == count) mesh.SetUVs(ch, uv); }
                var colors = src0.colors; if (colors.Length == count) mesh.colors = colors;
                mesh.subMeshCount = src0.subMeshCount;
                for (int sm = 0; sm < src0.subMeshCount; sm++)
                {
                    var tris = src0.GetTriangles(sm);
                    if (mirrored) for (int i = 0; i + 2 < tris.Length; i += 3) { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
                    mesh.SetTriangles(tris, sm);
                }
                mesh.boneWeights = weights; mesh.bindposes = bindPoses;
                mesh.RecalculateBounds();

                var go = new GameObject(part.name); go.transform.SetParent(root.transform, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh; smr.sharedMaterials = part.sharedMaterials; smr.bones = bones; smr.rootBone = bones[(int)RigBone.Hips];
                var b = mesh.bounds; b.Expand(0.35f); smr.localBounds = b; smr.updateWhenOffscreen = false;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            Object.DestroyImmediate(src);

            var rig = root.AddComponent<AnimalRig>(); rig.bones = bones; rig.motion = motion;
            root.SetActive(false);
            return root;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        static BoneWeight Weigh(Vector3 p, Shape s, float left)
        {
            var w = new float[MotionData.BoneCount];
            float y = p.y, x = p.x, ax = Mathf.Abs(x);
            float side = Smooth(-0.04f, 0.04f, x * left);
            float back = Smooth(s.zBody - 0.10f, s.zBody - 0.16f, p.z);

            float rest = 1f;
            float head = Smooth(s.neck - 0.035f, s.neck + 0.035f, y); w[(int)RigBone.Head] = head; rest -= head;

            float leg = rest * (1f - Smooth(s.crotch, s.crotch + 0.12f, y)) * (1f - back);
            float shin = 1f - Smooth(s.knee - 0.03f, s.knee + 0.03f, y);
            w[(int)RigBone.LeftThigh] = leg * side * (1f - shin); w[(int)RigBone.LeftShin] = leg * side * shin;
            w[(int)RigBone.RightThigh] = leg * (1f - side) * (1f - shin); w[(int)RigBone.RightShin] = leg * (1f - side) * shin;
            rest -= leg;

            float arm = rest * Smooth(s.hand - 0.04f, s.hand, y) * (1f - Smooth(s.shoulder, s.shoulder + 0.05f, y)) * Smooth(s.armInner, s.armInner + 0.04f, ax) * (1f - back);
            float mid = (s.shoulder + s.hand) * 0.5f, fore = 1f - Smooth(mid - 0.03f, mid + 0.03f, y);
            bool isLeft = x * left > 0f;
            w[(int)(isLeft ? RigBone.LeftForeArm : RigBone.RightForeArm)] = arm * fore; w[(int)(isLeft ? RigBone.LeftArm : RigBone.RightArm)] = arm * (1f - fore);
            rest -= arm;

            float spine = rest * Smooth(s.crotch, s.crotch + 0.18f, y);
            w[(int)RigBone.Spine] = spine; w[(int)RigBone.Hips] = rest - spine;

            int i0 = -1, i1 = -1, i2 = -1, i3 = -1;
            for (int pass = 0; pass < 4; pass++)
            {
                int best = -1; float bw = 0f;
                for (int i = 0; i < w.Length; i++) if (w[i] > bw && i != i0 && i != i1 && i != i2) { bw = w[i]; best = i; }
                if (pass == 0) i0 = best; else if (pass == 1) i1 = best; else if (pass == 2) i2 = best; else i3 = best;
            }
            float sum = 0f; foreach (var idx in new[] { i0, i1, i2, i3 }) if (idx >= 0) sum += w[idx];
            if (sum < 1e-5f) return new BoneWeight { boneIndex0 = (int)RigBone.Hips, weight0 = 1f };
            var bw4 = new BoneWeight();
            if (i0 >= 0) { bw4.boneIndex0 = i0; bw4.weight0 = w[i0] / sum; }
            if (i1 >= 0) { bw4.boneIndex1 = i1; bw4.weight1 = w[i1] / sum; }
            if (i2 >= 0) { bw4.boneIndex2 = i2; bw4.weight2 = w[i2] / sum; }
            if (i3 >= 0) { bw4.boneIndex3 = i3; bw4.weight3 = w[i3] / sum; }
            return bw4;
        }

        /// <summary>How much each bone is responsible for (for checking the skinning).</summary>
        public static string DebugWeights(AnimalKind kind)
        {
            var t = GetTemplate(kind); if (t == null) return "no template";
            var sum = new double[MotionData.BoneCount]; int verts = 0;
            foreach (var smr in t.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var bw in smr.sharedMesh.boneWeights) { verts++; sum[bw.boneIndex0] += bw.weight0; sum[bw.boneIndex1] += bw.weight1; sum[bw.boneIndex2] += bw.weight2; sum[bw.boneIndex3] += bw.weight3; }
            var sb = new System.Text.StringBuilder(kind + ": " + verts + " vertices; ");
            for (int i = 0; i < sum.Length; i++) sb.Append((RigBone)i + "=" + (100 * sum[i] / verts).ToString("0.0") + "% ");
            return sb.ToString();
        }

        [SerializeField] Transform[] bones;
        [SerializeField] MotionData motion;
        Quaternion[] pose, target;
        float phase;
        float punchBlend;
        bool started;

        public Transform Bone(RigBone b) => bones[(int)b];
        /// <summary>How far through the walking / running cycle (0..1).</summary>
        public float Phase => phase;

        static readonly float[] Amount = { 0.6f, 0.7f, 0.55f, 0.8f, 0.5f, 0.8f, 0.5f, 0.95f, 0.95f, 0.95f, 0.95f };

        static readonly float[] PunchAmount = { 0.5f, 0.6f, 0.4f, 1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f };

        void EnsureStarted()
        {
            if (started) return;
            started = true; pose = new Quaternion[MotionData.BoneCount]; target = new Quaternion[MotionData.BoneCount];
            for (int i = 0; i < pose.Length; i++) pose[i] = Quaternion.identity;
        }

        /// <summary>
        /// Moves the bones for this frame. speed = how fast the animal really moves. punch = how far through a punch
        /// it is (0..1), or -1 when it is not punching.
        /// </summary>
        public void Tick(float dt, float speed, bool running, float referenceSpeed, float punch)
        {
            if (motion == null || bones == null) return;
            EnsureStarted();
            bool moving = speed > 0.6f;
            var clip = running ? motion.run : motion.walk;

            if (moving)
            {
                float ratio = Mathf.Clamp(speed / Mathf.Max(0.1f, referenceSpeed), 0.5f, 1.5f);
                float cyclesPerSecond = (running ? 2.4f : 1.9f) * ratio;
                phase = Mathf.Repeat(phase + dt * cyclesPerSecond, 1f);
            }
            float tClip = phase * (clip.frameCount / clip.fps);

            punchBlend = Mathf.MoveTowards(punchBlend, punch >= 0f ? 1f : 0f, dt * 9f);
            float tPunch = punch >= 0f ? Mathf.Lerp(motion.punch.windowStart, motion.punch.windowEnd, Mathf.Clamp01(punch)) : motion.punch.windowStart;

            float k = 1f - Mathf.Exp(-18f * dt);
            for (int i = 0; i < MotionData.BoneCount; i++)
            {
                var want = moving ? Quaternion.Slerp(Quaternion.identity, MotionData.Sample(clip, i, tClip, true), Amount[i]) : Quaternion.identity;
                bool upper = i >= (int)RigBone.Spine && i <= (int)RigBone.RightForeArm;
                if (upper && punchBlend > 0.001f)
                    want = Quaternion.Slerp(want, Quaternion.Slerp(Quaternion.identity, MotionData.Sample(motion.punch, i, tPunch, false), PunchAmount[i]), Mathf.SmoothStep(0f, 1f, punchBlend));
                pose[i] = Quaternion.Slerp(pose[i], want, k);
            }
            Apply();
        }

        /// <summary>Shows one exact moment of an animation (used by the tests).</summary>
        public void ShowPose(MotionClipData clip, float time, bool loop, bool upperBodyOnly)
        {
            EnsureStarted();
            for (int i = 0; i < MotionData.BoneCount; i++)
            {
                bool upper = i >= (int)RigBone.Spine && i <= (int)RigBone.RightForeArm;
                pose[i] = Quaternion.Slerp(Quaternion.identity, (!upperBodyOnly || upper) ? MotionData.Sample(clip, i, time, loop) : Quaternion.identity, clip == motion.punch ? PunchAmount[i] : Amount[i]);
            }
            Apply();
        }

        void Apply()
        {
            var turn = transform.rotation;
            for (int i = 0; i < bones.Length; i++) bones[i].rotation = turn * pose[i];
        }
    }
}
