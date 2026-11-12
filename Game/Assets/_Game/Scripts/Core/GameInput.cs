using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonBreach
{
    /// <summary>
    /// Keyboard (WASD / arrows, Space dash, Esc or P pause) and gamepad (left stick, A / right trigger dash, Start pause).
    /// The hidden self-test drives the game through <see cref="BotActive"/> instead of real keys.
    /// Move is in game space (y down).
    /// </summary>
    public static class GameInput
    {
        public static bool BotActive;
        public static Vector2 BotMove;
        public static bool BotDash;

        public static Vector2 Move
        {
            get
            {
                UsingStick = false;
                if (BotActive) return BotMove;
                Vector2 v = Vector2.zero;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y += 1;
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y -= 1;
                }
                var g = Gamepad.current;
                if (g != null && v == Vector2.zero)
                {
                    var s = g.leftStick.ReadValue();
                    if (s.sqrMagnitude > 0.04f) { v = new Vector2(s.x, -s.y); UsingStick = true; }
                }
                return v;
            }
        }

        /// <summary>Set by Move: true when the value came from a gamepad stick (a partial tilt walks slower; keys are always full speed).</summary>
        public static bool UsingStick;

        public static bool DashPressed()
        {
            if (BotActive) { bool d = BotDash; BotDash = false; return d; }
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.spaceKey.wasPressedThisFrame) ||
                   (g != null && (g.buttonSouth.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame));
        }

        public static bool PausePressed()
        {
            if (BotActive) return false;
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) ||
                   (g != null && g.startButton.wasPressedThisFrame);
        }

        public static bool ScreenshotPressed()
        {
            var k = Keyboard.current;
            return k != null && k.f12Key.wasPressedThisFrame;
        }
    }
}
