using System;
using System.Drawing;
using DriveAheadBossRush.Core;
using DriveAheadBossRush.Gameplay.Particles;

namespace DriveAheadBossRush.Gameplay.Projectiles
{
    public sealed class Mine : Projectile
    {
        public Vec2 Pos;
        public Vec2 Vel;
        public float Fuse;
        public float Radius = 14f;

        public Mine(Vec2 pos, Vec2 vel)
        {
            Pos = pos;
            Vel = vel;
            Fuse = 1.1f + Rng.NextFloat(-0.2f, 0.4f);
        }

        public override void Update(float dt, Game game)
        {
            Fuse -= dt;
            Vel.Y += game.Gravity * dt;
            Pos += Vel * dt;

             var p = Pos;
            var v = Vel;
            Vec2 n;
            game.Arena.ResolveWorld(ref p, ref v, Radius, out n);
            Pos = p;
            Vel = v * 0.92f;

            if (Fuse <= 0f)
            {
                Explode(game);
                Alive = false;
            }
        }

        private void Explode(Game game)
        {
            float force = 950f;
            float range = 170f;

            for (int i = 0; i < 40; i++)
                game.Particles.Add(Particle.Spark(Pos, Rng.Chance(0.6f) ? Colors.NeonYellow : Colors.NeonMagenta));

            game.Camera.AddShake(10f, 0.22f);

            ApplyBlast(game, game.Player);
            ApplyBlast(game, game.Boss);
            for (int i = 0; i < game.Npcs.Count; i++)
                ApplyBlast(game, game.Npcs[i]);

            void ApplyBlast(Game g, Gameplay.Car car)
            {
                if (car == null || !car.Alive) return;

                var d = car.Pos - Pos;
                float dist = d.Length();
                if (dist < 1f) dist = 1f;
                if (dist > range) return;

                var dir = d / dist;
                float k = (1f - dist / range);
                car.Vel += dir * (force * k);
                car.AngVel += (dir.X * 0.8f) * (2.2f * k);

            }
        }

        public override void Draw(Graphics g, Vec2 cam)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Fuse * 9.5f);
            var c = Fuse < 0.35f ? Colors.Danger : Colors.NeonYellow;

            DrawUtil.GlowCircle(g, new Vec2(Pos.X + cam.X, Pos.Y + cam.Y), Radius * (1.0f + 0.35f * pulse), c, 0.8f);

            using (var b = new SolidBrush(Color.FromArgb(240, Colors.Panel2)))
                g.FillEllipse(b, Pos.X + cam.X - Radius, Pos.Y + cam.Y - Radius, Radius * 2, Radius * 2);

            using (var pen = new Pen(Color.FromArgb(200, c), 2f))
                g.DrawEllipse(pen, Pos.X + cam.X - Radius, Pos.Y + cam.Y - Radius, Radius * 2, Radius * 2);
        }
    }
}
