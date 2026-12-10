using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyInteriors.Demo
{
    /// <summary>The only place the demo reads input (Input System mouse and keyboard). It turns the pointer into rays for the builder of the
    /// room shown: LMB place or pick up, R rotate, RMB drag orbit, wheel zoom, Del delete, Esc drop the selection, Ctrl+Z undo, Ctrl+Y or
    /// Ctrl+Shift+Z redo, Tab hide UI, H show the hint.</summary>
    [AddComponentMenu("Cozy Interiors/Demo/Builder Input")]
    public sealed class BuilderInput : MonoBehaviour
    {
        /// <summary>The rooms and actions.</summary>
        public DemoRooms demo;
        /// <summary>The UI, so clicks on a panel do not reach the room.</summary>
        public BuilderUi ui;
        /// <summary>Camera the pointer rays start from.</summary>
        public Camera cam;
        /// <summary>The orbit camera the right button and wheel drive.</summary>
        public OrbitCamera orbit;

        Vector2 lastPointer;

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var b = demo != null ? demo.Builder : null;
            if (b == null || cam == null) return;
            if (mouse != null)
            {
                var pos = mouse.position.ReadValue();
                bool overUi = ui != null && ui.IsOverUi(pos);
                var ray = cam.ScreenPointToRay(pos);
                if (b.Selected != null) { if (overUi) b.HideGhost(); else b.UpdateGhost(ray); }
                if (mouse.leftButton.wasPressedThisFrame && !overUi)
                {
                    if (b.Selected != null) { if (!b.TryPlace()) demo.Tell(b.LastMessage); }
                    else if (b.PickUp(ray)) b.UpdateGhost(ray);
                }
                if (mouse.rightButton.isPressed && !mouse.rightButton.wasPressedThisFrame && orbit != null) orbit.Orbit(pos - lastPointer);
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f && !overUi && orbit != null) orbit.Zoom(Mathf.Sign(wheel));
                if (kb != null && (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) && !overUi)
                {
                    if (b.Held != null && b.Held.instance != null)
                    {
                        // a held item goes back first, then the ray aims at where it went back to
                        var at = b.Held.instance.transform.position + Vector3.up * 0.05f;
                        b.Cancel();
                        b.Delete(new Ray(cam.transform.position, at - cam.transform.position));
                    }
                    else if (!b.Delete(ray) && b.LastMessage.Length > 0) demo.Tell(b.LastMessage);
                }
                lastPointer = pos;
            }
            if (kb == null) return;
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed || kb.leftCommandKey.isPressed || kb.rightCommandKey.isPressed;
            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (kb.rKey.wasPressedThisFrame && !ctrl) b.Rotate(shift ? -1 : 1);
            if (kb.escapeKey.wasPressedThisFrame) b.Cancel();
            if (ctrl && kb.zKey.wasPressedThisFrame) { if (shift) demo.Redo(); else demo.Undo(); }
            if (ctrl && kb.yKey.wasPressedThisFrame) demo.Redo();
            if (kb.tabKey.wasPressedThisFrame && ui != null) ui.ToggleHidden();
            if (kb.hKey.wasPressedThisFrame && ui != null) ui.ShowHint();
        }
    }
}
