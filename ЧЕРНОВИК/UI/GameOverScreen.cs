using System;
using System.Drawing;
using System.Windows.Forms;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.UI
{
    public sealed class GameOverScreen
    {
        private int _index;
        private float _t;

        public bool PlayerWon;
        public bool IsDraw;
        public int Earned;

        public Action OnMenu;
        public Action OnRetry;

        private readonly string[] _items = { "Retry", "Main Menu" };

        public void Update(float dt)
        {
            _t += dt;

            if (Input.Pressed(Keys.Left) || Input.Pressed(Keys.A)) _index = (_index - 1 + _items.Length) % _items.Length;
            if (Input.Pressed(Keys.Right) || Input.Pressed(Keys.D)) _index = (_index + 1) % _items.Length;

            if (Input.Pressed(Keys.Enter) || Input.Pressed(Keys.Space))
            {
                if (_index == 0) OnRetry?.Invoke();
                else OnMenu?.Invoke();
            }
        }

        public void Draw(Graphics g, Rectangle bounds, string subtitle)
        {
            DrawUtil.FillGradientRect(g, bounds, Colors.Bg0, Colors.Bg1);

            using (var fTitle = new Font("Segoe UI", 48f, FontStyle.Bold))
            using (var f = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (var fSmall = new Font("Segoe UI", 12f, FontStyle.Bold))
            {
                string title = IsDraw ? "DRAW" : (PlayerWon ? "VICTORY" : "DEFEAT");
                var sz = g.MeasureString(title, fTitle);
                DrawUtil.DrawShadowText(g, title, fTitle, new Vec2((bounds.Width - sz.Width) / 2f, bounds.Height * 0.18f),
                    IsDraw ? Colors.NeonYellow : (PlayerWon ? Colors.NeonGreen : Colors.Danger), 5f);

                DrawUtil.DrawShadowText(g, subtitle ?? "", f, new Vec2(bounds.Width * 0.5f - 240f, bounds.Height * 0.34f), Colors.Text, 3f);
                DrawUtil.DrawShadowText(g, $"Money earned: {Earned}", f, new Vec2(bounds.Width * 0.5f - 240f, bounds.Height * 0.40f), Colors.NeonYellow, 3f);

                DrawUtil.DrawShadowText(g, "←/→ select • Enter confirm", fSmall, new Vec2(26, bounds.Height - 40), Colors.MutedText, 2f);

                float cx = bounds.Width * 0.5f;
                float y = bounds.Height * 0.55f;

                for (int i = 0; i < _items.Length; i++)
                {
                    bool sel = i == _index;
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(_t * 6f + i);
                    float scale = sel ? (1f + 0.05f * pulse) : 1f;

                    var text = _items[i];
                    var s = g.MeasureString(text, f);
                    float x = cx + (i == 0 ? -1 : 1) * 220f - s.Width / 2f;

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
