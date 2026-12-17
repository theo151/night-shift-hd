using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#endif

namespace NightShift
{
    /// <summary>
    /// One place for game input: keyboard plus any gamepad the Input System knows (Xbox, DualShock 4, DualSense, Switch Pro,
    /// generic XInput). Gameplay asks for actions, not keys.
    ///
    /// Pad layout (Xbox names / PlayStation names):
    ///   RT / R2 throttle · LT / L2 brake and reverse · left stick steer · A / Cross handbrake (drift) and climb ·
    ///   RB / R1 boost · LB / L1 descend · Y / Triangle lift on/off · X / Square interact · B / Circle holo-mask ·
    ///   View / Touchpad camera · Menu / Options pause. Menus: stick or d-pad to move, A / Cross confirm, B / Circle back.
    /// Rumble follows hits and drifts. On PlayStation pads the light bar follows heat.
    /// </summary>
    public static class Controls
    {
#if ENABLE_INPUT_SYSTEM
        static Gamepad G => Gamepad.current;
        static bool Down(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.wasPressedThisFrame;
        static bool Held(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.isPressed;
#endif
        public static bool Connected
        {
            get {
#if ENABLE_INPUT_SYSTEM
                return G != null;
#else
                return false;
#endif
            }
        }
        /// <summary>"xbox", "ps" or "" (keyboard), for button prompts.</summary>
        public static string Family
        {
            get {
#if ENABLE_INPUT_SYSTEM
                if (G == null) return "";
                return G is DualShockGamepad ? "ps" : "xbox";
#else
                return "";
#endif
            }
        }

        static float Legacy(string axis) { try { return Input.GetAxisRaw(axis); } catch { return 0; } }

        // ---- driving
        public static float Steer
        {
            get {
                float k = Legacy("Horizontal");
#if ENABLE_INPUT_SYSTEM
                if (G != null) { float s = G.leftStick.x.ReadValue(); if (Mathf.Abs(s) > .08f) k = Mathf.Sign(s) * Mathf.Pow(Mathf.InverseLerp(.08f, 1, Mathf.Abs(s)), 1.35f); }
#endif
                return Mathf.Clamp(k, -1, 1);
            }
        }
        public static float Throttle
        {
            get {
                float k = Mathf.Max(0, Legacy("Vertical"));
#if ENABLE_INPUT_SYSTEM
                if (G != null) k = Mathf.Max(k, G.rightTrigger.ReadValue());
#endif
                return k;
            }
        }
        public static float Brake
        {
            get {
                float k = Mathf.Max(0, -Legacy("Vertical"));
#if ENABLE_INPUT_SYSTEM
                if (G != null) k = Mathf.Max(k, G.leftTrigger.ReadValue());
#endif
                return k;
            }
        }
        public static bool Drift
        {
            get {
#if ENABLE_INPUT_SYSTEM
                if (G != null && Held(G.buttonSouth)) return true;
#endif
                return Input.GetKey(KeyCode.Space);
            }
        }
        public static bool Boost
        {
            get {
#if ENABLE_INPUT_SYSTEM
                if (G != null && Held(G.rightShoulder)) return true;
#endif
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
        }
        public static bool Dive
        {
            get {
#if ENABLE_INPUT_SYSTEM
                if (G != null && Held(G.leftShoulder)) return true;
#endif
                return Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            }
        }
        public static bool FlightToggle => Input.GetKeyDown(KeyCode.E) || PadDown(3);
        public static bool Interact => Input.GetKeyDown(KeyCode.G) || PadDown(2);
        public static bool Mask => Input.GetKeyDown(KeyCode.F) || PadDown(1);
        public static bool Camera => Input.GetKeyDown(KeyCode.V) || PadDown(10);
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape) || PadDown(9);

        // ---- menus
        public static bool Confirm => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || PadDown(0);
        public static bool Back => Input.GetKeyDown(KeyCode.Escape) || PadDown(1);
        public static Vector2 Look
        {
            get {
#if ENABLE_INPUT_SYSTEM
                if (G != null) { var v = G.rightStick.ReadValue(); if (v.sqrMagnitude > .02f) return v; }
#endif
                return Vector2.zero;
            }
        }
        public static Vector2 Move
        {
            get {
                var v = new Vector2(Legacy("Horizontal"), Legacy("Vertical"));
#if ENABLE_INPUT_SYSTEM
                if (G != null) { var s = G.leftStick.ReadValue(); if (s.sqrMagnitude > .03f) v = s; var dp = G.dpad.ReadValue(); if (dp.sqrMagnitude > .1f) v = dp; }
#endif
                return Vector2.ClampMagnitude(v, 1);
            }
        }
        /// <summary>A d-pad / stick flick this frame for menus: (-1,0,1) per axis, x right, y up.</summary>
        public static Vector2Int Nav
        {
            get {
                var n = Vector2Int.zero;
#if ENABLE_INPUT_SYSTEM
                if (G != null)
                {
                    if (Down(G.dpad.right)) n.x = 1; else if (Down(G.dpad.left)) n.x = -1;
                    if (Down(G.dpad.up)) n.y = 1; else if (Down(G.dpad.down)) n.y = -1;
                    var s = G.leftStick.ReadValue();
                    if (n == Vector2Int.zero && (Mathf.Abs(s.x) > .6f || Mathf.Abs(s.y) > .6f) && !stickHeld) { stickHeld = true; if (Mathf.Abs(s.x) > Mathf.Abs(s.y)) n.x = s.x > 0 ? 1 : -1; else n.y = s.y > 0 ? 1 : -1; }
                    if (Mathf.Abs(s.x) < .35f && Mathf.Abs(s.y) < .35f) stickHeld = false;
                }
#endif
                return n;
            }
        }
        static bool stickHeld;
        /// <summary>A quick-answer pick on the d-pad: left 0, up 1, right 2, down 3; -1 when nothing was pressed.</summary>
        public static int Choice
        {
            get {
#if ENABLE_INPUT_SYSTEM
                var g = G; if (g == null) return -1;
                if (Down(g.dpad.left)) return 0; if (Down(g.dpad.up)) return 1; if (Down(g.dpad.right)) return 2; if (Down(g.dpad.down)) return 3;
#endif
                return -1;
            }
        }

        /// <summary>Buttons by index: 0 south, 1 east, 2 west, 3 north, 4 LB, 5 RB, 9 start/options, 10 select/touchpad.</summary>
        public static bool PadDown(int i)
        {
#if ENABLE_INPUT_SYSTEM
            var g = G; if (g == null) return false;
            switch (i)
            {
                case 0: return Down(g.buttonSouth); case 1: return Down(g.buttonEast); case 2: return Down(g.buttonWest); case 3: return Down(g.buttonNorth);
                case 4: return Down(g.leftShoulder); case 5: return Down(g.rightShoulder); case 9: return Down(g.startButton);
                case 10: return Down(g.selectButton) || (g is DualShockGamepad ds && Down(ds.touchpadButton));
            }
#endif
            return false;
        }

        // ---- feel
        static float rumbleLo, rumbleHi, rumbleUntil;
        /// <summary>Kick the motors: low = body thump, high = buzz. Decays on its own.</summary>
        public static void Rumble(float low, float high, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            if (G == null || !Save.D.rumble) return;
            rumbleLo = Mathf.Max(rumbleLo, low); rumbleHi = Mathf.Max(rumbleHi, high); rumbleUntil = Mathf.Max(rumbleUntil, Time.unscaledTime + seconds);
            G.SetMotorSpeeds(rumbleLo, rumbleHi);
#endif
        }
        /// <summary>Called every frame by the game: fades rumble, keeps a drift buzz, sets the PlayStation light bar.</summary>
        public static void Tick(float driftBuzz, Color light)
        {
#if ENABLE_INPUT_SYSTEM
            var g = G; if (g == null) return;
            if (Time.unscaledTime > rumbleUntil) { rumbleLo = Mathf.MoveTowards(rumbleLo, 0, Time.unscaledDeltaTime * 4); rumbleHi = Mathf.MoveTowards(rumbleHi, 0, Time.unscaledDeltaTime * 4); }
            float hi = Save.D.rumble ? Mathf.Max(rumbleHi, driftBuzz) : 0, lo = Save.D.rumble ? rumbleLo : 0;
            g.SetMotorSpeeds(lo, hi);
            if (g is DualShockGamepad ds) ds.SetLightBarColor(light);
#endif
        }
        public static void Silence()
        {
#if ENABLE_INPUT_SYSTEM
            G?.SetMotorSpeeds(0, 0); rumbleLo = rumbleHi = 0;
#endif
        }
    }
}
