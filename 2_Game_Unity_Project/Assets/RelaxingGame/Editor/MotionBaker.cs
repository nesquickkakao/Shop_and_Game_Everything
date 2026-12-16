using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RelaxingGame.EditorTools
{
    /// <summary>
    /// Reads the downloaded Mixamo files (rig + idle, walking, running, punching) and saves the bone rotations of every frame in
    /// Resources/Motion/Motion.asset. The humanoid character itself is not needed in the game afterwards.
    /// </summary>
    public static class MotionBaker
    {
        const string SourceDir = "Assets/RelaxingGame/Editor/MotionSource/";
        const string OutPath = "Assets/RelaxingGame/Resources/Motion/Motion.asset";
        static readonly string[] MixamoNames =
        {
            "Hips", "Spine1", "Head", "LeftArm", "LeftForeArm", "RightArm", "RightForeArm", "LeftUpLeg", "LeftLeg", "RightUpLeg", "RightLeg"
        };

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "mixamorig:" + name || t.name == name) return t;
            return null;
        }

        static AnimationClip ClipOf(string file)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(SourceDir + file))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
            return null;
        }

        [MenuItem("Relaxing Game/Bake the animations")]
        public static void Bake()
        {
            var log = new StringBuilder();
            AssetDatabase.Refresh();
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourceDir + "Rig.fbx");
            if (rigPrefab == null) { Debug.LogError("MotionSource/Rig.fbx is missing"); return; }
            var rig = Object.Instantiate(rigPrefab);
            var bones = MixamoNames.Select(n => Find(rig.transform, n)).ToArray();
            for (int i = 0; i < bones.Length; i++) if (bones[i] == null) { Debug.LogError("Bone not found: " + MixamoNames[i]); return; }
            var leftHand = Find(rig.transform, "LeftHand"); var rightHand = Find(rig.transform, "RightHand");

            Quaternion[] Pose() => bones.Select(b => Quaternion.Inverse(rig.transform.rotation) * b.rotation).ToArray();

            var idle = ClipOf("Idle.fbx"); idle.SampleAnimation(rig, 0f);
            var rest = Pose();
            float leftSign = Mathf.Sign(rig.transform.InverseTransformPoint(bones[(int)RigBone.LeftThigh].position).x - rig.transform.InverseTransformPoint(bones[(int)RigBone.Hips].position).x);
            log.AppendLine("left side is on x sign " + leftSign);

            var data = ScriptableObject.CreateInstance<MotionData>(); data.leftSign = leftSign;
            MotionClipData BakeClip(string file, string name)
            {
                var clip = ClipOf(file);
                if (clip == null) throw new System.Exception("no animation in " + file);
                float fps = 30f; int frames = Mathf.Max(2, Mathf.RoundToInt(clip.length * fps));
                var result = new MotionClipData { name = name, fps = fps, duration = clip.length, frameCount = frames, frames = new Quaternion[frames * MotionData.BoneCount] };
                var reach = new float[frames];
                for (int f = 0; f < frames; f++)
                {
                    clip.SampleAnimation(rig, Mathf.Min(clip.length, f / fps));
                    var pose = Pose();
                    for (int b = 0; b < pose.Length; b++)
                    {
                        var delta = pose[b] * Quaternion.Inverse(rest[b]);
                        if (name == "punch" && (b == (int)RigBone.Hips || b == (int)RigBone.Spine || b == (int)RigBone.Head))
                        {
                            var twist = new Quaternion(0f, delta.y, 0f, delta.w); float mag = Mathf.Sqrt(twist.y * twist.y + twist.w * twist.w);
                            twist = mag > 1e-5f ? new Quaternion(0f, twist.y / mag, 0f, twist.w / mag) : Quaternion.identity;
                            delta = Quaternion.Inverse(Quaternion.Slerp(Quaternion.identity, twist, 0.8f)) * delta;
                        }
                        result.frames[f * MotionData.BoneCount + b] = delta;
                    }
                    var hips = rig.transform.InverseTransformPoint(bones[0].position);
                    float lr = rig.transform.InverseTransformPoint(leftHand.position).z - hips.z, rr = rig.transform.InverseTransformPoint(rightHand.position).z - hips.z;
                    reach[f] = Mathf.Max(lr, rr);
                }
                log.AppendLine($"{name}: {clip.length:0.00}s, {frames} frames, looping={clip.isLooping}");
                for (int b = 0; b < MotionData.BoneCount; b++) { float mx = 0f; for (int f = 0; f < frames; f++) mx = Mathf.Max(mx, Quaternion.Angle(Quaternion.identity, result.frames[f * MotionData.BoneCount + b])); log.AppendLine($"   {(RigBone)b,-12} max turn {mx:0} deg"); }
                if (name == "punch")
                {
                    int hit = 0; float best = float.MinValue; int searchTo = Mathf.Min(frames - 1, Mathf.RoundToInt(2.0f * fps));
                    var peaks = new List<int>();
                    for (int f = 2; f < searchTo; f++) if (reach[f] > reach[f - 1] && reach[f] >= reach[f + 1] && reach[f] > reach.Average() ) peaks.Add(f);
                    foreach (var f in peaks) log.AppendLine($"  punch peak at {f / fps:0.00}s reach {reach[f]:0.00}");
                    hit = peaks.Count > 0 ? peaks[0] : frames / 3; best = reach[hit];
                    result.windowHit = hit / fps; result.windowStart = Mathf.Max(0f, result.windowHit - 0.30f); result.windowEnd = Mathf.Min(clip.length, result.windowHit + 0.30f);
                    log.AppendLine($"  chosen punch: {result.windowStart:0.00} .. {result.windowHit:0.00} .. {result.windowEnd:0.00}  (reach {best:0.00})");
                }
                return result;
            }
            data.walk = BakeClip("Walk.fbx", "walk"); data.run = BakeClip("Run.fbx", "run"); data.punch = BakeClip("Punch.fbx", "punch");

            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            AssetDatabase.DeleteAsset(OutPath);
            AssetDatabase.CreateAsset(data, OutPath);
            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(rig);
            File.WriteAllText("C:/Users/Admin/AppData/Local/Temp/bake_log.txt", log.ToString());
            Debug.Log(log.ToString());
        }

        public static void BakeAndExit() { Bake(); EditorApplication.Exit(0); }
    }
}
