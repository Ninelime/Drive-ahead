using System;

namespace DriveAheadBossRush.Core
{
    public static class Rng
    {
        private static readonly Random _r = new Random();

        public static float NextFloat(float min, float max)
        {
            return (float)(_r.NextDouble() * (max - min) + min);
        }

        public static int NextInt(int min, int maxExclusive) => _r.Next(min, maxExclusive);

        public static bool Chance(float p) => _r.NextDouble() < p;
    }
}
