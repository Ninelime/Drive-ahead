using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DriveAheadBossRush.Core;
using DriveAheadBossRush.Gameplay;
using DriveAheadBossRush.Gameplay.Upgrades;
using DriveAheadBossRush.Persistence;

namespace DriveAheadBossRush.UI
{
    public sealed class GarageScreen
    {
        private int _index;
        private float _t;

        public Action OnBack;
        public Action<SaveData> OnSaveChanged;

        public void Update(float dt, SaveData save)
        {
            _t += dt;

            if (Input.Pressed(Keys.Escape)) OnBack?.Invoke();
            if (Input.Pressed(Keys.Down) || Input.Pressed(Keys.S)) _index = (_index + 1) % UpgradeCatalog.All.Count;
            if (Input.Pressed(Keys.Up) || Input.Pressed(Keys.W)) _index = (_index - 1 + UpgradeCatalog.All.Count) % UpgradeCatalog.All.Count;

            if (Input.Pressed(Keys.Enter) || Input.Pressed(Keys.Space))
                TryBuy(save);
        }

        private void TryBuy(SaveData save)
        {
            var u = UpgradeCatalog.All[_index];
            int current = GetLevel(save, u.Type);
            if (current >= u.MaxLevel) return;

            int cost = u.CostForLevel(current + 1);
            if (save.Money < cost) return;

            save.Money -= cost;
            SetLevel(save, u.Type, current + 1);
            OnSaveChanged?.Invoke(save);
        }

        private static int GetLevel(SaveData s, UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Wheels: return s.WheelsLevel;
                case UpgradeType.Bumper: return s.BumperLevel;
                case UpgradeType.Nitro: return s.NitroLevel;
                case UpgradeType.Armor: return s.ArmorLevel;
                default: return 0;
            }
        }

        private static void SetLevel(SaveData s, UpgradeType t, int v)
        {
            switch (t)
            {
                case UpgradeType.Wheels: s.WheelsLevel = v; break;
                case UpgradeType.Bumper: s.BumperLevel = v; break;
                case UpgradeType.Nitro: s.NitroLevel = v; break;
                case UpgradeType.Armor: s.ArmorLevel = v; break;
            }
        }

        public void Draw(Graphics g, Rectangle bounds, SaveData save)
        {
            DrawUtil.FillGradientRect(g, bounds, Colors.Bg0, Colors.Bg1);

            float w = bounds.Width;
            float h = bounds.Height;

            using (var fTitle = new Font("Segoe UI", 34f, FontStyle.Bold))
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
            {
                var title = "GARAGE: CAR MODIFICATION";
                var sz = g.MeasureString(title, fTitle);
                DrawUtil.DrawShadowText(g, title, fTitle, new Vec2((w - sz.Width) / 2f, h * 0.08f), Colors.Text, 4f);

                DrawUtil.DrawShadowText(g, $"Money: {save.Money}", f, new Vec2(26, 22), Colors.NeonYellow, 2f);
                DrawUtil.DrawShadowText(g, "↑/↓ select • Enter buy • ESC back", f, new Vec2(26, h - 46), Colors.MutedText, 2f);
            }

            float listW = w * 0.46f;
            float boxH = 72f;
            float x = w * 0.08f;
            float startY = h * 0.22f;

            for (int i = 0; i < UpgradeCatalog.All.Count; i++)
            {
                var u = UpgradeCatalog.All[i];
                bool sel = i == _index;

                float pulse = 0.5f + 0.5f * (float)Math.Sin(_t * 5.0f + i);
                float scale = sel ? (1f + 0.02f * pulse) : 1f;

                var r = new RectangleF(x, startY + i * (boxH + 18f), listW, boxH);
                var rr = new RectangleF(r.X + (r.Width - r.Width * scale) / 2f, r.Y + (r.Height - r.Height * scale) / 2f, r.Width * scale, r.Height * scale);

                DrawUtil.FillRoundedRect(g, rr, 16f, sel ? Colors.Panel2 : Colors.Panel, Colors.Panel);
                DrawUtil.DrawRoundedRect(g, rr, 16f, Color.FromArgb(sel ? 220 : 120, Color.White), 2f);

                int lvl = GetLevel(save, u.Type);
                int nextCost = (lvl < u.MaxLevel) ? u.CostForLevel(lvl + 1) : 0;

                using (var f0 = new Font("Segoe UI", 14f, FontStyle.Bold))
                using (var f1 = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (var f2 = new Font("Segoe UI", 12f, FontStyle.Bold))
                {
                    DrawUtil.DrawShadowText(g, $"{u.Name}  Lv {lvl}/{u.MaxLevel}", f0, new Vec2(rr.X + 18, rr.Y + 12), Colors.Text, 2f);
                    DrawUtil.DrawShadowText(g, u.Description, f1, new Vec2(rr.X + 18, rr.Y + 40), Colors.MutedText, 2f);

                    string costText = (lvl >= u.MaxLevel) ? "MAX" : $"Cost: {nextCost}";
                    var sz = g.MeasureString(costText, f2);
                    DrawUtil.DrawShadowText(g, costText, f2, new Vec2(rr.Right - sz.Width - 18, rr.Y + 24), lvl >= u.MaxLevel ? Colors.NeonGreen : Colors.NeonYellow, 2f);
                }
            }

            DrawPreview(g, bounds, save);
        }

        private void DrawPreview(Graphics g, Rectangle bounds, SaveData save)
        {
            float w = bounds.Width;
            float h = bounds.Height;

            var panel = new RectangleF(w * 0.58f, h * 0.22f, w * 0.34f, h * 0.58f);
            DrawUtil.FillRoundedRect(g, panel, 18f, Colors.Panel2, Colors.Panel);
            DrawUtil.DrawRoundedRect(g, panel, 18f, Color.FromArgb(160, Color.White), 2f);

            var u = UpgradeCatalog.All[_index];
            int lvl = GetLevel(save, u.Type);
            int next = Math.Min(lvl + 1, u.MaxLevel);

            var current = MakePreviewCar(save, u.Type, lvl);
            var after = MakePreviewCar(save, u.Type, next);

            float cx = panel.X + panel.Width * 0.50f;
            float cy = panel.Y + panel.Height * 0.56f;

            using (var f0 = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (var f1 = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var f2 = new Font("Segoe UI", 10.5f, FontStyle.Regular))
            {
                DrawUtil.DrawShadowText(g, "LIVE PREVIEW", f0, new Vec2(panel.X + 16, panel.Y + 14), Colors.Text, 2f);
                DrawUtil.DrawShadowText(g, $"{u.Name}", f1, new Vec2(panel.X + 16, panel.Y + 42), Colors.NeonCyan, 2f);

                float spacing = panel.Width * 0.24f;
                DrawMiniCar(g, current, new Vec2(cx - spacing, cy), "Current");
                DrawMiniCar(g, after, new Vec2(cx + spacing, cy), (lvl >= u.MaxLevel ? "Max" : "After"));

                string info = (lvl >= u.MaxLevel) ? "This upgrade is maxed." : "Preview shows what changes BEFORE purchase.";
                DrawUtil.DrawShadowText(g, info, f2, new Vec2(panel.X + 16, panel.Bottom - 56), Colors.MutedText, 2f);
            }
        }

        private static PlayerCar MakePreviewCar(SaveData save, UpgradeType focus, int focusLevel)
        {
            int wheels = save.WheelsLevel;
            int bumper = save.BumperLevel;
            int nitro = save.NitroLevel;
            int armor = save.ArmorLevel;

            switch (focus)
            {
                case UpgradeType.Wheels: wheels = focusLevel; break;
                case UpgradeType.Bumper: bumper = focusLevel; break;
                case UpgradeType.Nitro: nitro = focusLevel; break;
                case UpgradeType.Armor: armor = focusLevel; break;
            }

            var p = new PlayerCar();
            ApplyUpgradesPreview(p, wheels, bumper, nitro, armor);

            p.Pos = new Vec2(0, 0);
            p.Angle = 0;
            p.NitroCharge = 1f;
            p.NitroTime = nitro > 0 ? 0.25f : 0f;

            return p;
        }

        private static void ApplyUpgradesPreview(PlayerCar p, int wheels, int bumper, int nitro, int armor)
        {
            p.MaxSpeed = 340f + 28f * wheels;
            p.MoveAccel = 820f + 60f * wheels;
            p.Grip = 0.90f + 0.012f * wheels;
            p.JumpImpulse = 480f + 26f * wheels;
            p.WheelR = 16f + 1.0f * wheels;

            p.BumperPower = 1.0f + 0.18f * bumper;
            p.NitroStrength = nitro;

            p.ArmorCharges = armor;
            p.Mass = 1.0f + 0.05f * armor + 0.04f * bumper;
        }

        private static void DrawMiniCar(Graphics g, PlayerCar car, Vec2 center, string label)
        {
            var stage = new RectangleF(center.X - 110, center.Y + 44, 220, 10);
            using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillRectangle(b, stage);
            using (var p = new Pen(Color.FromArgb(160, Colors.NeonCyan), 2f))
                g.DrawRectangle(p, stage.X, stage.Y, stage.Width, stage.Height);

            var state = g.Save();
            g.TranslateTransform(center.X, center.Y);
            DrawCarLocal(g, car);
            g.Restore(state);

            using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                var sz = g.MeasureString(label, f);
                DrawUtil.DrawShadowText(g, label, f, new Vec2(center.X - sz.Width / 2f, center.Y + 64), Colors.Text, 2f);
            }
        }

        private static void DrawCarLocal(Graphics g, PlayerCar car)
        {
            float BodyW = car.BodyW;
            float BodyH = car.BodyH;
            float WheelR = car.WheelR;

            DrawWheelLocal(g, -BodyW * 0.36f, BodyH * 0.46f, WheelR, car.Primary);
            DrawWheelLocal(g, +BodyW * 0.36f, BodyH * 0.46f, WheelR, car.Primary);

            var rect = new RectangleF(-BodyW / 2f, -BodyH / 2f, BodyW, BodyH);
            using (var br = new LinearGradientBrush(rect, Color.FromArgb(255, car.Primary), Color.FromArgb(255, car.Secondary), LinearGradientMode.Vertical))
                g.FillPath(br, DrawUtil.RoundedRect(rect, 10f));
            using (var pen = new Pen(Color.FromArgb(220, Color.White), 2f))
                g.DrawPath(pen, DrawUtil.RoundedRect(rect, 10f));

            float bump = 10f + 4f * car.BumperPower;
            PointF[] nose =
            {
                new PointF(BodyW/2f, -BodyH/2f),
                new PointF(BodyW/2f + bump, 0),
                new PointF(BodyW/2f, BodyH/2f),
            };
            using (var nb = new SolidBrush(Color.FromArgb(230, Colors.NeonYellow)))
                g.FillPolygon(nb, nose);

            if (car.BumperPower >= 1.54f)
            {
                using (var penSpear = new Pen(Color.FromArgb(230, Color.White), 3f) { LineJoin = LineJoin.Round })
                {
                    g.DrawLine(penSpear, BodyW / 2f + bump - 2f, 0, BodyW / 2f + bump + 16f, 0);
                    g.DrawLine(penSpear, BodyW / 2f + bump + 16f, 0, BodyW / 2f + bump + 8f, -6f);
                    g.DrawLine(penSpear, BodyW / 2f + bump + 16f, 0, BodyW / 2f + bump + 8f, +6f);
                }
            }

            float headR = car.HeadRadius;
            using (var b = new SolidBrush(Color.FromArgb(255, Colors.Text)))
                g.FillEllipse(b, -headR, -BodyH * 0.95f - headR, headR * 2, headR * 2);
            using (var penH = new Pen(Color.FromArgb(230, car.Primary), 2f))
                g.DrawEllipse(penH, -headR, -BodyH * 0.95f - headR, headR * 2, headR * 2);

            if (car.ArmorCharges > 0)
            {
                for (int i = 0; i < car.ArmorCharges; i++)
                {
                    float r = headR + 10f + i * 4f;
                    using (var penA = new Pen(Color.FromArgb(160, Colors.NeonCyan), 2f))
                        g.DrawEllipse(penA, -r, -BodyH * 0.95f - r, r * 2, r * 2);
                }
            }

            if (car.NitroStrength > 0)
            {
                float active = car.NitroTime > 0f ? 1f : 0.3f;
                float scale = 0.7f + 0.2f * car.NitroStrength;
                DrawUtil.GlowCircle(g, new Vec2(-BodyW * 0.60f, 0), 10f * scale, Colors.NeonCyan, 0.65f * active);
            }
        }

        private static void DrawWheelLocal(Graphics g, float x, float y, float r, Color primary)
        {
            using (var b = new SolidBrush(Color.FromArgb(230, 18, 18, 24)))
                g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
            using (var p = new Pen(Color.FromArgb(160, primary), 2f))
                g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);

            using (var p2 = new Pen(Color.FromArgb(95, Color.White), 2f))
            {
                g.DrawLine(p2, x, y, x + r * 0.9f, y);
                g.DrawLine(p2, x, y, x, y + r * 0.9f);
            }
        }
    }
}
