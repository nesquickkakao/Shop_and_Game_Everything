using System;
using UnityEngine;

namespace RelaxingGame
{
    /// <summary>The bones that the walking, running and punching animations move (the same on every animal).</summary>
    public enum RigBone { Hips, Spine, Head, LeftArm, LeftForeArm, RightArm, RightForeArm, LeftThigh, LeftShin, RightThigh, RightShin }

    [Serializable]
    public class MotionClipData
    {
        public string name;
        public float fps = 30f, duration;
        public int frameCount;
        /// <summary>frameCount x RigBone count rotations: how far each bone is turned from the standing pose (in model space).</summary>
        public Quaternion[] frames;
        /// <summary>For the punch: the part of the clip that holds one punch, and the moment the fist is farthest out.</summary>
        public float windowStart, windowHit, windowEnd;
    }

    /// <summary>
    /// The walking, running and punching animations, baked once from the downloaded Mixamo files (Relaxing Game > Bake the animations).
    /// Only bone rotations are kept, so the game does not need the humanoid character the files were made for.
    /// </summary>
    public class MotionData : ScriptableObject
    {
        public const int BoneCount = 11;
        /// <summary>Which side of the model the left limbs are on (+1 or -1 along x) in the source animations.</summary>
        public float leftSign = 1f;
        public MotionClipData walk, run, punch;

        public static MotionData Load() => Resources.Load<MotionData>("Motion/Motion");

        /// <summary>The rotation of one bone at a time (looping or not), blended between the two neighbouring frames.</summary>
        public static Quaternion Sample(MotionClipData clip, int bone, float time, bool loop)
        {
            float f = time * clip.fps;
            int n = clip.frameCount;
            int i0, i1; float k;
            if (loop) { f = Mathf.Repeat(f, n); i0 = Mathf.FloorToInt(f) % n; i1 = (i0 + 1) % n; k = f - Mathf.Floor(f); }
            else { f = Mathf.Clamp(f, 0f, n - 1); i0 = Mathf.Min(n - 1, Mathf.FloorToInt(f)); i1 = Mathf.Min(n - 1, i0 + 1); k = f - i0; }
            return Quaternion.Slerp(clip.frames[i0 * BoneCount + bone], clip.frames[i1 * BoneCount + bone], k);
        }
    }
}
