using System;

namespace DriveAheadBossRush.Core
{
    public static class Math2D
    {
        public const float Pi = 3.14159265358979323846f;

        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static float WrapAngle(float a)
        {
            while (a > Pi) a -= 2f * Pi;
            while (a < -Pi) a += 2f * Pi;
            return a;
        }
    }
}
