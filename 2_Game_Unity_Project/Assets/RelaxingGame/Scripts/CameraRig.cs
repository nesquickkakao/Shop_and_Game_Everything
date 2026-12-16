using UnityEngine;
using UnityEngine.InputSystem;

namespace RelaxingGame
{
    /// <summary>
    /// The one camera of the game. On the menus it looks at the stage where the three animals stand;
    /// while playing it follows the player's animal and the mouse turns it around.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public enum Mode { Stage, Follow }

        public Camera Cam { get; private set; }
        public Mode CurrentMode { get; private set; } = Mode.Stage;
        public float Yaw = 0f, Pitch = 22f, Distance = 17f;
        public bool MouseLook = true;
        /// <summary>Moves the menu stage to the right of the screen (so the sign-in panel fits on the left).</summary>
        public float StageShift;
        /// <summary>Moves the stage up on the screen (so the animal cards do not cover the animals).</summary>
        public float StageLift;

        Animal target;
        Vector3 stageCenter, stageDirection = Vector3.back;
        Vector3 smoothPos; Quaternion smoothRot;
        bool placed;

        public void Init()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera"; go.transform.SetParent(transform, false);
            Cam = go.AddComponent<Camera>(); Cam.fieldOfView = 55f; Cam.nearClipPlane = 0.3f; Cam.farClipPlane = 1500f;
            Cam.clearFlags = CameraClearFlags.Skybox; Cam.backgroundColor = new Color(0.62f, 0.80f, 0.95f);
            go.AddComponent<AudioListener>();
        }

        /// <summary>Menu view: look at the stage from a side where nothing is in the way.</summary>
        public void ShowStage(Vector3 center, Vector3 towardCamera)
        {
            CurrentMode = Mode.Stage; stageCenter = center; stageDirection = towardCamera.normalized; target = null; placed = false;
        }

        public void Follow(Animal animal)
        {
            CurrentMode = Mode.Follow; target = animal; placed = false;
            if (animal != null) Yaw = animal.transform.eulerAngles.y;
        }

        public Vector3 StageCameraPosition(float sway = 0f)
        {
            var side = Vector3.Cross(Vector3.up, stageDirection);
            return stageCenter + stageDirection * 26f + Vector3.up * 8.5f + side * sway;
        }

        void LateUpdate()
        {
            if (Cam == null) return;
            Vector3 wantPos; Quaternion wantRot;
            if (CurrentMode == Mode.Stage || target == null)
            {
                wantPos = StageCameraPosition(Mathf.Sin(Time.unscaledTime * 0.25f) * 5f);
                var camRight = Vector3.Cross(Vector3.up, -stageDirection);
                wantRot = Quaternion.LookRotation(stageCenter + Vector3.up * (2.8f - StageLift) - camRight * StageShift - wantPos, Vector3.up);
            }
            else
            {
                if (MouseLook && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                {
                    var d = Mouse.current.delta.ReadValue();
                    Yaw += d.x * 0.12f; Pitch = Mathf.Clamp(Pitch - d.y * 0.10f, 4f, 65f);
                    Distance = Mathf.Clamp(Distance - Mouse.current.scroll.ReadValue().y * 0.01f, 8f, 34f);
                }
                var focus = target.transform.position + Vector3.up * (target.Def.ModelHeight * 0.7f);
                var rot = Quaternion.Euler(Pitch, Yaw, 0);
                float dist = Distance * (0.55f + target.Def.ModelHeight * 0.09f);
                var desired = focus - rot * Vector3.forward * dist;
                var dir = desired - focus;
                if (Physics.SphereCast(focus, 0.6f, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<Animal>() == null && hit.collider.GetComponent<PickupItem>() == null)
                    desired = focus + dir.normalized * Mathf.Max(1.5f, hit.distance - 0.4f);
                wantPos = desired; wantRot = Quaternion.LookRotation(focus + Vector3.up * 0.5f - desired, Vector3.up);
            }

            if (!placed) { smoothPos = wantPos; smoothRot = wantRot; placed = true; }
            float k = 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            smoothPos = Vector3.Lerp(smoothPos, wantPos, CurrentMode == Mode.Follow ? 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime) : k);
            smoothRot = Quaternion.Slerp(smoothRot, wantRot, k);
            Cam.transform.SetPositionAndRotation(smoothPos, smoothRot);
        }
    }
}
