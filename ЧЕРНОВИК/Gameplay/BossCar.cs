using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using DriveAheadBossRush.Core;
using DriveAheadBossRush.Gameplay.Projectiles;
using DriveAheadBossRush.Gameplay.Particles;

namespace DriveAheadBossRush.Gameplay
{
    public enum BossType { Laser, Mine, Spawner }

    public sealed class BossCar : Car
    {
        public BossType Type;
        private float _abilityTimer;

        public BossCar(BossType type)
        {
            Type = type;
            IsPlayer = false;

             MoveAccel = 760f;
            MaxSpeed = 340f;
            JumpImpulse = 520f;
            Grip = 0.90f;
            BumperPower = 1.35f;

            switch (Type)
            {
                case BossType.Laser:
                     Primary = Colors.NeonMagenta;
                    Secondary = Colors.Panel2;
                    BodyW = 124f;
                    BodyH = 24f;
                    WheelR = 18f;
                    Mass = 1.60f;
                    HeadRadius = 13f;
                    _abilityTimer = 1.0f;
                    break;

                case BossType.Mine:
                     Primary = Colors.NeonYellow;
                    Secondary = Colors.Panel2;
                    BodyW = 92f;
                    BodyH = 44f;
                    WheelR = 17f;
                    Mass = 1.40f;
                    HeadRadius = 16f;
                    BumperPower = 1.55f;
                    _abilityTimer = 0.85f;
                    break;

                case BossType.Spawner:
                     Primary = Colors.NeonGreen;
                    Secondary = Colors.Panel2;
                    BodyW = 142f;
                    BodyH = 28f;
                    WheelR = 18f;
                    Mass = 1.80f;
                    HeadRadius = 14f;
                    BumperPower = 1.45f;
                    _abilityTimer = 1.2f;
                    break;
            }
        }
 
          public override Vec2 HeadWorld
        {
            get
            {
                float lift = 0f;

                 if (Type == BossType.Laser)
                    lift = -12f;  
                else if (Type == BossType.Spawner)
                    lift = -10f;  
 
                var local = new Vec2(0, -BodyH * 0.95f + lift);  
                return Pos + Vec2.Rotate(local, Angle);
            }
        }
        public override void Update(float dt, Game game)
        {
            base.Update(dt, game);
            if (!Alive || game.Player == null || !game.Player.Alive) return;

             Vec2 aim = game.Player.HeadWorld + game.Player.Vel * 0.26f;
            float dx = aim.X - Pos.X;
            float dir = dx < 0 ? -1f : 1f;

            float desired = 120f;
            if (Math.Abs(dx) > desired) ApplyDrive(dir, dt);

            if (Grounded)
            {
                bool playerAbove = aim.Y < Pos.Y - 80f;
                bool close = Math.Abs(dx) < 170f;
                if (playerAbove || close) TryJump();
            }

            _abilityTimer -= dt;
            if (_abilityTimer <= 0f)
            {
                switch (Type)
                {
                    case BossType.Laser:
                        SpawnMeteors(game);
                        _abilityTimer = 10.0f;
                        break;

                    case BossType.Mine:
                        DropMine(game);
                        _abilityTimer = 1.05f;
                        break;

                    case BossType.Spawner:
                        SpawnNpc(game);
                        _abilityTimer = 2.05f;
                        break;
                }
            }
        }

        private void SpawnMeteors(Game game)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = Rng.NextFloat(60f, game.Arena.Width - 60f);
                var m = new Meteor(
                    new Vec2(x, -40f),
                    Rng.NextFloat(900f, 1200f)
                );
                game.Projectiles.Add(m);
            }
        }

        private void DropMine(Game game)
        {
            Vec2 drop = Pos + new Vec2(Rng.NextFloat(-10, 10), -BodyH * 0.8f);
            Vec2 vel = new Vec2(Rng.NextFloat(-60, 60), -140f);
            game.Projectiles.Add(new Mine(drop, vel));
            game.Camera.AddShake(2f, 0.10f);
        }

        private void SpawnNpc(Game game)
        {
            Vec2 spawn;
            if (!game.TryGetNpcSpawnPoint(out spawn))
                spawn = new Vec2(game.Arena.Width * 0.5f, game.Arena.Height * 0.25f);

            var npc = new NPC(spawn);
            npc.Vel = new Vec2(Rng.NextFloat(-80, 80), 0);
            game.Npcs.Add(npc);

            for (int i = 0; i < 10; i++)
                game.Particles.Add(Particle.Spark(npc.Pos, Colors.NeonGreen));
        }

        public override void Draw(Graphics g, Vec2 cam)
        {
            if (!Alive) return;

            var bodyCenter = new PointF(Pos.X + cam.X, Pos.Y + cam.Y);
            var state = g.Save();
            g.TranslateTransform(bodyCenter.X, bodyCenter.Y);
            g.RotateTransform(Angle * 180f / Math2D.Pi);

            using (var sb = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillEllipse(sb, -BodyW * 0.70f, BodyH * 0.70f, BodyW * 1.40f, WheelR * 1.65f);

            DrawWheel(g, -BodyW * 0.38f, BodyH * 0.48f);
            DrawWheel(g, +BodyW * 0.38f, BodyH * 0.48f);

            var rect = new RectangleF(-BodyW / 2f, -BodyH / 2f, BodyW, BodyH);
            using (var br = new LinearGradientBrush(rect, Color.FromArgb(255, Primary), Color.FromArgb(255, Secondary), LinearGradientMode.Vertical))
                g.FillPath(br, DrawUtil.RoundedRect(rect, 10f));

             if (Type == BossType.Laser)
            {
                var turret = new RectangleF(-18f, -BodyH / 2f - 16f, 58f, 18f);
                using (var b = new SolidBrush(Color.FromArgb(230, 30, 30, 40)))
                    g.FillPath(b, DrawUtil.RoundedRect(turret, 6f));
                using (var p = new Pen(Color.FromArgb(200, Colors.NeonMagenta), 2f))
                    g.DrawPath(p, DrawUtil.RoundedRect(turret, 6f));
                using (var p = new Pen(Color.FromArgb(230, Color.White), 3f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(p, turret.Right - 4f, turret.Y + turret.Height / 2f,
                                   turret.Right + 30f, turret.Y + turret.Height / 2f);
            }
            else if (Type == BossType.Mine)
            {
                var cabin = new RectangleF(-20f, -BodyH / 2f - 26f, 40f, 26f);
                using (var br2 = new LinearGradientBrush(cabin,
                    Color.FromArgb(230, 70, 60, 30),
                    Color.FromArgb(230, 20, 20, 20),
                    LinearGradientMode.Vertical))
                    g.FillPath(br2, DrawUtil.RoundedRect(cabin, 8f));

                using (var pen2 = new Pen(Color.FromArgb(210, Colors.NeonYellow), 2f))
                    g.DrawPath(pen2, DrawUtil.RoundedRect(cabin, 8f));

                using (var p = new Pen(Color.FromArgb(200, Color.White), 3f))
                {
                    g.DrawLine(p, BodyW / 2f, -BodyH / 2f, BodyW / 2f + 14f, -BodyH / 2f + 8f);
                    g.DrawLine(p, BodyW / 2f, BodyH / 2f, BodyW / 2f + 14f, BodyH / 2f - 8f);
                }
            }
            else if (Type == BossType.Spawner)
            {
                var bar = new RectangleF(BodyW / 2f - 6f, -BodyH / 2f - 4f, 18f, BodyH + 8f);
                using (var b = new SolidBrush(Color.FromArgb(230, Colors.NeonGreen)))
                    g.FillPath(b, DrawUtil.RoundedRect(bar, 6f));
                using (var p = new Pen(Color.FromArgb(220, Color.White), 2f))
                    g.DrawPath(p, DrawUtil.RoundedRect(bar, 6f));
            }

            using (var pen = new Pen(Color.FromArgb(230, Color.White), 2f)
            { LineJoin = LineJoin.Round })
                g.DrawPath(pen, DrawUtil.RoundedRect(rect, 10f));

            g.Restore(state);

             base.Draw(g, cam);
        }
    }
}
