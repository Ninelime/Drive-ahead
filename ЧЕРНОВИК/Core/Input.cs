using System.Collections.Generic;
using System.Windows.Forms;

namespace DriveAheadBossRush.Core
{
    public static class Input
    {
        private static readonly HashSet<Keys> _down = new HashSet<Keys>();
        private static readonly HashSet<Keys> _pressed = new HashSet<Keys>();

        public static void BeginFrame() => _pressed.Clear();

        public static void KeyDown(Keys k)
        {
            if (_down.Add(k))
                _pressed.Add(k);
        }

        public static void KeyUp(Keys k) => _down.Remove(k);

        public static bool Down(Keys k) => _down.Contains(k);
        public static bool Pressed(Keys k) => _pressed.Contains(k);
    }
}
