using System;
using System.Drawing;
using System.Windows.Forms;
using DriveAheadBossRush.Core;
using DriveAheadBossRush.Gameplay;

namespace DriveAheadBossRush.UI
{
    public sealed class BossSelectScreen
    {
        private int _index;
        private float _t;

        public Action OnBack;
        public Action<BossType> OnPick;

        private readonly (string title, string desc, BossType type, Color color)[] _bosses =
        {
            ("LASER BOSS", "Long tank. Predictive beam aims for your head.", BossType.Laser, Colors.NeonMagenta),
            ("MINE BOSS", "Tall bruiser. Drops mines; chaos in the air.", BossType.Mine, Colors.NeonYellow),
            ("SPAWNER BOSS", "Wide rammer. Spawns small swarm cars.", BossType.Spawner, Colors.NeonGreen),
        };

        public void Update(float dt)
        {
            _t += dt;

            if (Input.Pressed(Keys.Escape)) OnBack?.Invoke();
            if (Input.Pressed(Keys.Left) || Input.Pressed(Keys.A)) _index = (_index - 1 + _bosses.Length) % _bosses.Length;
            if (Input.Pressed(Keys.Right) || Input.Pressed(Keys.D)) _index = (_index + 1) % _bosses.Length;

            if (Input.Pressed(Keys.Enter) || Input.Pressed(Keys.Space))
                OnPick?.Invoke(_bosses[_index].type);
        }

        public void Draw(Graphics g, Rectangle bounds)
        {
            DrawUtil.FillGradientRect(g, bounds, Colors.Bg0, Colors.Bg1);

            using (var fTitle = new Font("Segoe UI", 38f, FontStyle.Bold))
            using (var f = new Font("Segoe UI", 14f, FontStyle.Bold))
            using (var fSmall = new Font("Segoe UI", 12f, FontStyle.Bold))
            {
                string title = "SELECT YOUR BOSS";
                var sz = g.MeasureString(title, fTitle);
                DrawUtil.DrawShadowText(g, title, fTitle, new Vec2((bounds.Width - sz.Width) / 2f, bounds.Height * 0.12f), Colors.Text, 4f);

                DrawUtil.DrawShadowText(g, "←/→ choose • Enter fight • ESC back", fSmall, new Vec2(26, bounds.Height - 40), Colors.MutedText, 2f);

                float y = bounds.Height * 0.34f;
                float cardW = bounds.Width * 0.22f;
                float gap = bounds.Width * 0.06f;
                float startX = bounds.Width * 0.5f - (cardW * 1.5f + gap);

                for (int i = 0; i < _bosses.Length; i++)
                {
                    bool sel = i == _index;
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(_t * 6f + i);
                    float scale = sel ? (1f + 0.05f * pulse) : 1f;

                    var r = new RectangleF(startX + i * (cardW + gap), y, cardW, bounds.Height * 0.42f);
                    var rr = new RectangleF(r.X + (r.Width - r.Width * scale) / 2f, r.Y + (r.Height - r.Height * scale) / 2f, r.Width * scale, r.Height * scale);

                    DrawUtil.FillRoundedRect(g, rr, 18f, Colors.Panel2, Colors.Panel);
                    DrawUtil.DrawRoundedRect(g, rr, 18f, Color.FromArgb(sel ? 240 : 120, Color.White), 2f);

                    var info = _bosses[i];
                    DrawUtil.DrawShadowText(g, info.title, f, new Vec2(rr.X + 18, rr.Y + 20), info.color, 2f);
                    DrawUtil.DrawShadowText(g, info.desc, fSmall, new Vec2(rr.X + 18, rr.Y + 54), Colors.MutedText, 2f);

                    // neon icon
                    float cx = rr.X + rr.Width * 0.5f;
                    float cy = rr.Y + rr.Height * 0.72f + (float)Math.Sin(_t * 2.0f + i) * 6f;
                    DrawUtil.GlowCircle(g, new Vec2(cx, cy), sel ? 36f : 30f, info.color, 0.65f);
                    using (var p = new Pen(Color.FromArgb(200, Color.White), 3f))
                        g.DrawEllipse(p, cx - 24, cy - 24, 48, 48);
                }
            }
        }
    }
}
