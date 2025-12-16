using System;
using System.Drawing;
using System.Windows.Forms;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.UI
{
    public sealed class MenuScreen
    {
        private int _index;
        private float _t;

        public Action OnStart;
        public Action OnGarage;
        public Action OnReset;
        public Action OnExit;

        private readonly string[] _items = { "Start Game", "Car Modification", "Reset Progress", "Exit" };

        public void Update(float dt)
        {
            _t += dt;
            if (Input.Pressed(Keys.Down) || Input.Pressed(Keys.S)) _index = (_index + 1) % _items.Length;
            if (Input.Pressed(Keys.Up) || Input.Pressed(Keys.W)) _index = (_index - 1 + _items.Length) % _items.Length;

            if (Input.Pressed(Keys.Enter) || Input.Pressed(Keys.Space))
            {
                if (_index == 0) OnStart?.Invoke();
                else if (_index == 1) OnGarage?.Invoke();
                else if (_index == 2) OnReset?.Invoke();
                else if (_index == 3) OnExit?.Invoke();
            }
        }

        public void Draw(Graphics g, Rectangle bounds, int money, int clears)
        {
            DrawUtil.FillGradientRect(g, bounds, Colors.Bg0, Colors.Bg1);

            // animated background arcs
            for (int i = 0; i < 16; i++)
            {
                float y = bounds.Height * 0.18f + i * 38f + (float)Math.Sin(_t * 1.3f + i) * 8f;
                DrawUtil.GlowCircle(g, new Vec2(bounds.Width * 0.08f + i * 70f, y), 10f, (i % 2 == 0) ? Colors.NeonCyan : Colors.NeonMagenta, 0.25f);
            }

            using (var fTitle = new Font("Segoe UI", 48f, FontStyle.Bold))
            using (var f = new Font("Segoe UI", 18f, FontStyle.Bold))
            using (var fSmall = new Font("Segoe UI", 12f, FontStyle.Bold))
            {
                string title = "DRIVE AHEAD: BOSS RUSH";
                var sz = g.MeasureString(title, fTitle);
                DrawUtil.DrawShadowText(g, title, fTitle, new Vec2((bounds.Width - sz.Width) / 2f, bounds.Height * 0.14f), Colors.Text, 5f);

                DrawUtil.DrawShadowText(g, $"Money: {money}   Clears: {clears}", fSmall, new Vec2(26, 20), Colors.NeonYellow, 2f);
                DrawUtil.DrawShadowText(g, "↑/↓ select • Enter confirm", fSmall, new Vec2(26, bounds.Height - 40), Colors.MutedText, 2f);

                float cx = bounds.Width * 0.5f;
                float startY = bounds.Height * 0.40f;

                for (int i = 0; i < _items.Length; i++)
                {
                    bool sel = i == _index;
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(_t * 6f + i);
                    float scale = sel ? (1f + 0.05f * pulse) : 1f;

                    var text = _items[i];
                    var s = g.MeasureString(text, f);
                    float x = cx - s.Width / 2f;
                    float y = startY + i * 60f;

                    var r = new RectangleF(x - 30f, y - 10f, s.Width + 60f, 52f);
                    var rr = new RectangleF(r.X + (r.Width - r.Width * scale) / 2f, r.Y + (r.Height - r.Height * scale) / 2f, r.Width * scale, r.Height * scale);

                    DrawUtil.FillRoundedRect(g, rr, 16f, sel ? Colors.Panel2 : Colors.Panel, Colors.Panel);
                    DrawUtil.DrawRoundedRect(g, rr, 16f, Color.FromArgb(sel ? 220 : 110, Color.White), 2f);

                    DrawUtil.DrawShadowText(g, text, f, new Vec2(rr.X + 30f, rr.Y + 10f), sel ? Colors.NeonCyan : Colors.Text, 2f);
                }
            }
        }
    }
}
