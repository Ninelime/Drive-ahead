using System;

namespace DriveAheadBossRush.Core
{
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        // Operators
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 v) => new Vec2(-v.X, -v.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);
        public static Vec2 operator *(float k, Vec2 a) => new Vec2(a.X * k, a.Y * k);

        public static Vec2 operator /(Vec2 a, float k)
        {
            if (Math.Abs(k) < 1e-6f) return new Vec2(0, 0);
            return new Vec2(a.X / k, a.Y / k);
        }

        // Helpers
        public float Length() => (float)Math.Sqrt(X * X + Y * Y);
        public float LengthSq() => X * X + Y * Y;

        public Vec2 Normalized()
        {
            float len = Length();
            if (len < 1e-6f) return new Vec2(0, 0);
            return this / len;
        }

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;

        public static Vec2 Rotate(Vec2 v, float rad)
        {
            float c = (float)Math.Cos(rad);
            float s = (float)Math.Sin(rad);
            return new Vec2(v.X * c - v.Y * s, v.X * s + v.Y * c);
        }

        public override string ToString() => $"({X:0.00}, {Y:0.00})";
    }
}
