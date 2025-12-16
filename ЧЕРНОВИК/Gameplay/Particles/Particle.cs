using System;
using System.Drawing;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay.Particles
{
    public sealed class Particle
    {
        public Vec2 Pos;
        public Vec2 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
        public bool Alive => Life > 0f;

        public void Update(float dt)
        {
            Life -= dt;
            Pos += Vel * dt;
            Vel *= 0.97f;
        }

        public void Draw(Graphics g, Vec2 cam)
        {
            if (!Alive) return;
            float a = Math2D.Clamp(Life / MaxLife, 0f, 1f);
            int aa = (int)(a * 220);
            using (var b = new SolidBrush(Color.FromArgb(aa, Color)))
                g.FillEllipse(b, Pos.X + cam.X - Size, Pos.Y + cam.Y - Size, Size * 2, Size * 2);
        }

        public static Particle Spark(Vec2 p, Color c)
        {
            return new Particle
            {
                Pos = p + new Vec2(Rng.NextFloat(-6, 6), Rng.NextFloat(-6, 6)),
                Vel = new Vec2(Rng.NextFloat(-1, 1), Rng.NextFloat(-1, 1)).Normalized() * Rng.NextFloat(80, 360),
                Life = 0.25f + Rng.NextFloat(0, 0.25f),
                MaxLife = 0.5f,
                Size = Rng.NextFloat(2, 5),
                Color = c
            };
        }
    }
}
