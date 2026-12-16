using UnityEngine;
using UnityEngine.InputSystem;

namespace RelaxingGame
{
    /// <summary>Turns the keyboard and mouse into orders for the player's animal.</summary>
    public class PlayerBrain : MonoBehaviour
    {
        public bool InputEnabled = true;
        Animal animal; CameraRig rig;

        public void Init(Animal a, CameraRig cameraRig) { animal = a; rig = cameraRig; }

        void Update()
        {
            if (animal == null) return;
            var kb = Keyboard.current;
            if (!InputEnabled || kb == null || !animal.Alive) { animal.MoveDir = Vector3.zero; animal.Sprint = false; return; }

            float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float z = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            var dir = Quaternion.Euler(0, rig != null ? rig.Yaw : 0f, 0) * new Vector3(x, 0, z);
            animal.MoveDir = Vector3.ClampMagnitude(dir, 1f);
            animal.Sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (kb.spaceKey.wasPressedThisFrame) animal.WantJump = true;

            var mouse = Mouse.current;
            bool attack = kb.fKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked);
            if (attack) GameManager.I?.PlayerAttack();

            for (int i = 0; i < 9; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) GameManager.I?.UseSlot(i);
        }
    }
}
