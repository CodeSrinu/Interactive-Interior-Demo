using UnityEngine;
using UnityEngine.InputSystem;

namespace InteriorDemo
{
    /// <summary>
    /// First-person walk and look. The crosshair highlights whatever it is on and pressing E opens the
    /// change panel for it — the camera never moves, so the room stays readable while you pick options.
    /// </summary>
    [AddComponentMenu("Interior Demo/Player Rig")]
    public class PlayerRig : MonoBehaviour
    {
        public Camera cam;
        public DemoUI ui;

        [Header("Body")]
        public float eyeHeight = 1.62f;
        public float walkSpeed = 2.6f;
        public float runSpeed = 4.4f;
        public float gravity = -20f;
        public float lookSensitivity = 0.11f;

        CharacterController cc;
        Vector3 velocity;
        float yaw = 180f, pitch;
        float bobPhase;

        DemoAction target;
        Renderer targetPart;
        int targetIndex = -1;
        bool targetSubtle;
        Renderer[] targetScope;

        DemoAction active;
        Renderer activePart;
        int activeIndex = -1;
        bool activeSubtle;
        Renderer[] activeScope;
        bool walked;

        public DemoAction Active => active;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cam == null) cam = Camera.main;
        }

        void Start()
        {
            yaw = transform.eulerAngles.y;
            SnapCamera();
            SetLocked(false);
        }

        void SnapCamera()
        {
            cam.transform.SetPositionAndRotation(
                transform.position + Vector3.up * eyeHeight,
                Quaternion.Euler(pitch, yaw, 0f));
        }

        void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (ui == null) return;

            if (!ui.Started)
            {
                walked = false;
                SetLocked(false);
                return;
            }
            if (!walked)
            {
                walked = true;
                SetLocked(true);
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (active != null)
            {
                // Panel open: stand still, camera locked, E or ESC goes back to the room.
                if (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) Close();
                UpdateCamera(dt);
                return;
            }

            // After ESC releases the mouse, a click anywhere takes it back.
            if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetLocked(true);

            // T always brings up the room-wide settings (time of day + floor theme).
            if (kb != null && kb.tKey.wasPressedThisFrame && ui.Settings != null)
            {
                OpenGlobal(ui.Settings);
                UpdateCamera(dt);
                return;
            }

            Walk(dt, kb, mouse);

            var found = Probe(out var part, out int index, out bool subtle, out var scope);
            if (found != target || part != targetPart)
            {
                target = found;
                targetPart = part;
                targetIndex = index;
                targetSubtle = subtle;
                targetScope = scope;
                ui.SetTarget(target);
                DemoHighlighter.Show(target, part, index, subtle, scope);
            }

            if (kb != null && kb.eKey.wasPressedThisFrame && target != null) Open(target);
            UpdateCamera(dt);
        }

        // ------------------------------------------------------------------ walk

        void Walk(float dt, Keyboard kb, Mouse mouse)
        {
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = mouse.delta.ReadValue() * lookSensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            }

            Vector2 input = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            }

            bool running = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            float speed = running ? runSpeed : walkSpeed;

            Vector3 wish = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            Vector3 want = wish * speed;
            float k = 1f - Mathf.Exp(-12f * dt);
            velocity.x = Mathf.Lerp(velocity.x, want.x, k);
            velocity.z = Mathf.Lerp(velocity.z, want.z, k);

            if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
            velocity.y += gravity * dt;

            cc.Move(velocity * dt);

            float planar = new Vector2(velocity.x, velocity.z).magnitude;
            bobPhase += planar * dt * 2.1f;
        }

        // ------------------------------------------------------------ panel open/close

        void Open(DemoAction a)
        {
            active = a;
            activePart = targetPart;
            activeIndex = targetIndex;
            activeSubtle = targetSubtle;
            activeScope = targetScope;
            ui.Open(a);
            ui.SetTarget(null);
            SetLocked(false);
            DemoHighlighter.Show(a, activePart, activeIndex, activeSubtle, activeScope);
            a.Changed += OnActiveChanged;
        }

        /// <summary>Opens a panel not tied to a world object (the room settings), clearing any world tint.</summary>
        void OpenGlobal(DemoAction a)
        {
            target = null;
            targetPart = null;
            targetIndex = -1;
            targetSubtle = false;
            targetScope = null;
            Open(a);
        }

        void Close()
        {
            if (active != null) active.Changed -= OnActiveChanged;
            active = null;
            activePart = null;
            activeIndex = -1;
            activeScope = null;
            ui.Close();
            DemoHighlighter.Clear();
            target = null;
            targetPart = null;
            targetIndex = -1;
            targetScope = null;
            SetLocked(true);
        }

        // Paint and floor swaps replace materials or whole pieces: rebuild the tint from the new state.
        void OnActiveChanged() => DemoHighlighter.Show(active, activePart, activeIndex, activeSubtle, activeScope);

        // ------------------------------------------------------------------ camera

        void UpdateCamera(float dt)
        {
            float planar = new Vector2(velocity.x, velocity.z).magnitude;
            float bob = Mathf.Sin(bobPhase) * 0.014f * Mathf.Clamp01(planar / walkSpeed);
            float sway = Mathf.Sin(bobPhase * 0.5f) * 0.6f * Mathf.Clamp01(planar / walkSpeed);

            Vector3 wantPos = transform.position + Vector3.up * (eyeHeight + bob);
            Quaternion wantRot = Quaternion.Euler(pitch, yaw, sway);
            cam.transform.SetPositionAndRotation(
                Vector3.Lerp(cam.transform.position, wantPos, 1f - Mathf.Exp(-22f * dt)),
                Quaternion.Slerp(cam.transform.rotation, wantRot, 1f - Mathf.Exp(-22f * dt)));
        }

        // ------------------------------------------------------------------ probe

        /// <summary>What the crosshair is on, the exact renderer hit, and its room-surface index if any.</summary>
        DemoAction Probe(out Renderer part, out int index, out bool subtle, out Renderer[] scope)
        {
            part = null;
            index = -1;
            subtle = false;
            scope = null;

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (!Physics.Raycast(ray, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                return null;

            DemoAction a = null;
            var proxy = hit.collider.GetComponentInParent<ActionProxy>();
            if (proxy != null)
            {
                a = proxy.action;
                part = hit.collider.GetComponentInParent<Renderer>();
                if (part == null) part = hit.collider.GetComponentInChildren<Renderer>();

                // A fixed group (ceiling tiles) highlights as one surface instead of one tile.
                if (proxy.scope != null && proxy.scope.Length > 0) scope = proxy.scope;
            }
            else
            {
                a = hit.collider.GetComponentInParent<DemoAction>();
            }

            if (a == null || hit.distance > a.reach) { part = null; scope = null; return null; }

            if (a is RoomAction room)
            {
                index = room.IndexOf(part);
                subtle = true;
            }
            else
            {
                subtle = proxy != null && proxy.subtle;
            }
            return a;
        }
    }
}
