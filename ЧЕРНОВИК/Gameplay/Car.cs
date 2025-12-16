using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay
{
    public class Car
    {
        public bool IsPlayer;
        public bool Alive = true;

        public Vec2 Pos;
        public Vec2 Vel;
        public float Angle;
        public float AngVel;

         public Vec2 PrevVel;
        public float PrevAngVel;

         public bool HeadTouchCarLast;
        public bool HeadTouchSurfaceLast;
        public bool HeadTouchBoundaryLast;
        public bool HeadTouchLaserLast;

        public float Mass = 1.0f;

        public float BodyW = 92f;
        public float BodyH = 30f;
        public float WheelR = 16f;

        public float MoveAccel = 840f;
        public float MaxSpeed = 360f;
        public float Grip = 0.92f;
        public float JumpImpulse = 480f;

        public float BumperPower = 1.0f;

        public float HeadRadius = 14f;
        public int ArmorCharges; 

        public Color Primary = Colors.NeonCyan;
        public Color Secondary = Colors.Panel2;

        public bool Grounded { get; protected set; }

        public float WorldRadius
        {
            get
            {
                float rx = BodyW * 0.50f;
                float ry = BodyH * 0.75f + WheelR * 0.25f;
                return (float)Math.Sqrt(rx * rx + ry * ry);
            }
        }

        public virtual Vec2 HeadWorld
        {
            get
            {
                var local = new Vec2(0, -BodyH * 0.95f);
                return Pos + Vec2.Rotate(local, Angle);
            }
        }

        public virtual void Update(float dt, Game game)
        {
            if (!Alive) return;

            PrevVel = Vel;
            PrevAngVel = AngVel;

            Vel.Y += game.Gravity * dt;
            Pos += Vel * dt;
            Angle = Math2D.WrapAngle(Angle + AngVel * dt);

            AngVel *= 0.985f;

            Vec2 n;
            Grounded = game.Arena.ResolveWorld(ref Pos, ref Vel, WorldRadius, out n);

            if (Grounded)
            {
                Vel.X *= Grip;
                AngVel *= 0.90f;
                Angle *= 0.990f;
            }
        }

        public void ApplyDrive(float dir, float dt)
        {
            Vel.X += dir * MoveAccel * dt;
            Vel.X = Math2D.Clamp(Vel.X, -MaxSpeed, MaxSpeed);
            AngVel += dir * 2.05f * dt;
        }

        public void TryJump()
        {
            if (!Grounded) return;
            Vel.Y = -JumpImpulse;
            AngVel += Rng.NextFloat(-1.6f, 1.6f);
        }

        public bool TryConsumeArmor()
        {
            if (ArmorCharges <= 0) return false;
            ArmorCharges--;
            return true;
        }

        public virtual void Draw(Graphics g, Vec2 cam)
        {
            if (!Alive) return;

            var bodyCenter = new PointF(Pos.X + cam.X, Pos.Y + cam.Y);

            var state = g.Save();
            g.TranslateTransform(bodyCenter.X, bodyCenter.Y);
            g.RotateTransform(Angle * 180f / Math2D.Pi);

            using (var sb = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillEllipse(sb, -BodyW * 0.62f, BodyH * 0.62f, BodyW * 1.24f, WheelR * 1.45f);

            DrawWheel(g, -BodyW * 0.36f, BodyH * 0.46f);
            DrawWheel(g, +BodyW * 0.36f, BodyH * 0.46f);

            var rect = new RectangleF(-BodyW / 2f, -BodyH / 2f, BodyW, BodyH);
            using (var br = new LinearGradientBrush(rect, Color.FromArgb(255, Primary), Color.FromArgb(255, Secondary), LinearGradientMode.Vertical))
                g.FillPath(br, DrawUtil.RoundedRect(rect, 10f));

            float bump = 10f + 4f * BumperPower;
            PointF[] nose =
            {
                new PointF(BodyW/2f, -BodyH/2f),
                new PointF(BodyW/2f + bump, 0),
                new PointF(BodyW/2f, BodyH/2f),
            };
            using (var nb = new SolidBrush(Color.FromArgb(230, Colors.NeonYellow)))
                g.FillPolygon(nb, nose);

            if (BumperPower >= 1.54f)
            {
                using (var penSpear = new Pen(Color.FromArgb(230, Color.White), 3f) { LineJoin = LineJoin.Round })
                {
                    g.DrawLine(penSpear, BodyW / 2f + bump - 2f, 0, BodyW / 2f + bump + 16f, 0);
                    g.DrawLine(penSpear, BodyW / 2f + bump + 16f, 0, BodyW / 2f + bump + 8f, -6f);
                    g.DrawLine(penSpear, BodyW / 2f + bump + 16f, 0, BodyW / 2f + bump + 8f, +6f);
                }
            }

            using (var pen = new Pen(Color.FromArgb(220, Color.White), 2f) { LineJoin = LineJoin.Round })
                g.DrawPath(pen, DrawUtil.RoundedRect(rect, 10f));

            var cRect = new RectangleF(-18f, -BodyH / 2f - 6f, 36f, 18f);
            using (var br2 = new LinearGradientBrush(cRect, Color.FromArgb(220, 70, 70, 90), Color.FromArgb(220, 20, 20, 30), LinearGradientMode.Vertical))
                g.FillPath(br2, DrawUtil.RoundedRect(cRect, 6f));
            using (var pen2 = new Pen(Color.FromArgb(180, Primary), 2f))
                g.DrawPath(pen2, DrawUtil.RoundedRect(cRect, 6f));

            g.Restore(state);

            var headWorld = HeadWorld;
            DrawUtil.GlowCircle(g, new Vec2(headWorld.X + cam.X, headWorld.Y + cam.Y), HeadRadius + 2f, Primary, 0.85f);
            using (var b = new SolidBrush(Color.FromArgb(255, Colors.Text)))
                g.FillEllipse(b, headWorld.X + cam.X - HeadRadius, headWorld.Y + cam.Y - HeadRadius, HeadRadius * 2, HeadRadius * 2);
            using (var penH = new Pen(Color.FromArgb(220, Primary), 2f))
                g.DrawEllipse(penH, headWorld.X + cam.X - HeadRadius, headWorld.Y + cam.Y - HeadRadius, HeadRadius * 2, HeadRadius * 2);

             if (ArmorCharges > 0)
            {
                for (int i = 0; i < ArmorCharges; i++)
                {
                    float r = HeadRadius + 12f + i * 5f;
                    using (var penA = new Pen(Color.FromArgb(120, Colors.NeonCyan), 2f))
                        g.DrawEllipse(penA, headWorld.X + cam.X - r, headWorld.Y + cam.Y - r, r * 2, r * 2);
                }
            }
        }

        protected void DrawWheel(Graphics g, float x, float y)
        {
            using (var b = new SolidBrush(Color.FromArgb(230, 18, 18, 24)))
                g.FillEllipse(b, x - WheelR, y - WheelR, WheelR * 2, WheelR * 2);
            using (var pen = new Pen(Color.FromArgb(160, Primary), 2f))
                g.DrawEllipse(pen, x - WheelR, y - WheelR, WheelR * 2, WheelR * 2);

            using (var pen2 = new Pen(Color.FromArgb(95, Color.White), 2f))
            {
                g.DrawLine(pen2, x, y, x + WheelR * 0.9f, y);
                g.DrawLine(pen2, x, y, x, y + WheelR * 0.9f);
            }
        }
    }
}
