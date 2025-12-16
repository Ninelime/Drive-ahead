using System.Drawing;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay
{
    public sealed class PlayerCar : Car
    {
        public float NitroCharge = 1f; // 0..1
        public float NitroTime;
        public int NitroStrength;

        public PlayerCar()
        {
            IsPlayer = true;
            Primary = Colors.NeonCyan;
            Secondary = Colors.Panel2;
            Mass = 1.0f;
        }

        public override void Update(float dt, Game game)
        {
            base.Update(dt, game);

            if (NitroTime > 0f)
            {
                NitroTime -= dt;
                Vel.X *= 1.008f;
            }
            else
            {
                NitroTime = 0f;
                NitroCharge = Math2D.Clamp(NitroCharge + dt * 0.10f, 0f, 1f);
            }
        }

        public void TryNitro(float dir)
        {
            if (NitroStrength <= 0) return;
            if (NitroCharge < 0.999f) return;

            NitroCharge = 0f;
            NitroTime = 0.33f + 0.12f * NitroStrength;

            Vel.X += dir * (420f + 150f * NitroStrength);
            AngVel += dir * 2.2f;
        }

        public override void Draw(Graphics g, Vec2 cam)
        {
            base.Draw(g, cam);

            if (NitroStrength > 0)
            {
                float active = NitroTime > 0 ? 1f : 0.25f;
                float scale = 0.7f + 0.2f * NitroStrength;

                var exhaustLocal = new Vec2(-BodyW * 0.60f, 0);
                var exhaust = Pos + Vec2.Rotate(exhaustLocal, Angle);

                DrawUtil.GlowCircle(g, new Vec2(exhaust.X + cam.X, exhaust.Y + cam.Y), 10f * scale, Colors.NeonCyan, 0.7f * active);
                using (var b = new SolidBrush(Color.FromArgb((int)(160 * active), Colors.NeonCyan)))
                    g.FillEllipse(b, exhaust.X + cam.X - 5f * scale, exhaust.Y + cam.Y - 3f * scale, 10f * scale, 6f * scale);
            }
        }
    }
}
