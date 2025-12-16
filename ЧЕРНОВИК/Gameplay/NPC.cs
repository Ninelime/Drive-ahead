using System;
using System.Drawing;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay
{
         public sealed class NPC : Car
    {
         public NPC(Vec2 pos)
        {
            Pos = pos;
            Vel = new Vec2(0f, 0f);

             Mass = 0.6f;
            WheelR = 10f;

            MaxSpeed = 240f;
            MoveAccel = 650f;
            Grip = 0.92f;
            JumpImpulse = 380f;

            BumperPower = 0.6f;
            ArmorCharges = 0;

            Alive = true;
        }

        public override void Update(float dt, Game game)
        {
            if (!Alive)
                return;

             Car target = game.Player;
            if (target != null && target.Alive)
            {
                float dx = target.Pos.X - Pos.X;
                float dir = Math.Sign(dx);

                ApplyDrive(dir, dt);

                 if (target.Pos.Y < Pos.Y - 40f && Grounded)
                    TryJump();
            }

             base.Update(dt, game);

              if (Grounded)
            {
                AngVel *= 0.7f;
                Angle *= 0.96f;
            }
        }

        public override void Draw(Graphics g, Vec2 cam)
        {
            if (!Alive)
                return;

            Vec2 p = Pos + cam;

             using (var body = new SolidBrush(Colors.Danger))
            using (var pen = new Pen(Color.Black, 2f))
            {
                g.TranslateTransform(p.X, p.Y);
                g.RotateTransform(Angle * 57.29578f);

                g.FillRectangle(body, -18, -10, 36, 20);
                g.DrawRectangle(pen, -18, -10, 36, 20);

                g.ResetTransform();
            }

             DrawWheel(g, cam, new Vec2(-12, 10));
            DrawWheel(g, cam, new Vec2(12, 10));

             DrawHead(g, cam);
        }

        private void DrawWheel(Graphics g, Vec2 cam, Vec2 offset)
        {
            Vec2 wp = Pos + Vec2.Rotate(offset, Angle) + cam;
            using (var b = new SolidBrush(Color.Black))
            {
                g.FillEllipse(
                    b,
                    wp.X - WheelR,
                    wp.Y - WheelR,
                    WheelR * 2f,
                    WheelR * 2f);
            }
        }

        private void DrawHead(Graphics g, Vec2 cam)
        {
            Vec2 h = HeadWorld + cam;

            using (var b = new SolidBrush(Color.White))
            using (var pen = new Pen(Color.Black, 2f))
            {
                g.FillEllipse(
                    b,
                    h.X - HeadRadius,
                    h.Y - HeadRadius,
                    HeadRadius * 2f,
                    HeadRadius * 2f);

                g.DrawEllipse(
                    pen,
                    h.X - HeadRadius,
                    h.Y - HeadRadius,
                    HeadRadius * 2f,
                    HeadRadius * 2f);
            }
        }
    }
}
