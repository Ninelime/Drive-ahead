using System;

namespace DriveAheadBossRush.Core
{
    public sealed class Camera2D
    {
        public Vec2 Position;
        public float ShakeStrength;
        public float ShakeTime;

        public void AddShake(float strength, float time)
        {
            if (strength > ShakeStrength) ShakeStrength = strength;
            if (time > ShakeTime) ShakeTime = time;
        }

        public Vec2 GetShakeOffset(float dt)
        {
            if (ShakeTime <= 0f)
            {
                ShakeStrength = 0f;
                return new Vec2(0, 0);
            }

            ShakeTime -= dt;
            float s = ShakeStrength * (ShakeTime / Math.Max(0.001f, ShakeTime + dt));
            return new Vec2(Rng.NextFloat(-s, s), Rng.NextFloat(-s, s));
        }
    }
}
