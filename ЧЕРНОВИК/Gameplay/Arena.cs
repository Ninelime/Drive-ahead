using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay
{
    public sealed class Arena
    {
        public float Width;
        public float Height;

         public readonly List<Vec2> Boundary = new List<Vec2>();
        public readonly List<RectangleF> Platforms = new List<RectangleF>();

         public readonly List<RectangleF> NpcSpawnZones = new List<RectangleF>();

        public static Arena CreateLaserArena(float w, float h)
        {
            var a = new Arena { Width = w, Height = h };

             a.Boundary.AddRange(
                BuildStadiumWithHump(
                    w * 0.50f,
                    h * 0.52f,
                    w * 0.43f,
                    h * 0.41f,
                    h * 0.10f,
                    w * 0.18f,
                    56
                )
            );

            a.Platforms.Clear();

            float ph = 18f;

               float yTop = h * 0.33f;

            a.Platforms.Add(new RectangleF(
                w * 0.19f,   // левая
                yTop,
                w * 0.22f,
                ph
            ));

            a.Platforms.Add(new RectangleF(
                w * 0.60f,   // правая
                yTop,
                w * 0.25f,
                ph
            ));

               float yMid = h * 0.55f;

            a.Platforms.Add(new RectangleF(
                w * 0.12f,
                yMid,
                w * 0.26f,
                ph
            ));

            a.Platforms.Add(new RectangleF(
                w * 0.52f,
                yMid,
                w * 0.36f,
                ph
            ));

 
            return a;
        }

        public static Arena CreateMineArena(float w, float h)
        {
            var a = new Arena { Width = w, Height = h };

             a.Boundary.AddRange(
                BuildHourglass(
                    w * 0.50f,
                    h * 0.52f,
                    w * 0.44f,
                    h * 0.42f,
                    w * 0.20f,
                    60
                )
            );

            a.Platforms.Clear();

            float ph = 18f;

               float yMid = h * 0.30f;

            a.Platforms.Add(new RectangleF(
                w * 0.32f,
                yMid,
                w * 0.36f,
                ph
            ));

               float yLowMid = h * 0.62f;

            a.Platforms.Add(new RectangleF(
                w * 0.20f,
                yLowMid,
                w * 0.25f,
                ph
            ));

            a.Platforms.Add(new RectangleF(
                w * 0.54f,
                yLowMid,
                w * 0.25f,
                ph
            ));

 
            return a;
        }


        public static Arena CreateSpawnerArena(float w, float h)
        {
            var a = new Arena { Width = w, Height = h };
            a.Boundary.AddRange(BuildDoubleBowl(w * 0.50f, h * 0.54f, w * 0.46f, h * 0.41f, 64));
            a.Platforms.Add(new RectangleF(w * 0.36f, h * 0.44f, w * 0.28f, 18f));

             a.NpcSpawnZones.Add(new RectangleF(w * 0.12f, h * 0.30f, w * 0.18f, h * 0.18f));
            a.NpcSpawnZones.Add(new RectangleF(w * 0.70f, h * 0.30f, w * 0.18f, h * 0.18f));
            return a;
        }

        public bool ResolveWorld(ref Vec2 pos, ref Vec2 vel, float radius, out Vec2 lastNormal)
        {
            bool grounded = false;
            lastNormal = new Vec2(0, -1);

            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 0; i < Boundary.Count; i++)
                {
                    var a = Boundary[i];
                    var b = Boundary[(i + 1) % Boundary.Count];
                    if (ResolveSegment(ref pos, ref vel, radius, a, b, out var n))
                    {
                        lastNormal = n;
                        if (n.Y < -0.55f) grounded = true;
                    }
                }
            }

            foreach (var plat in Platforms)
            {
                if (pos.X + radius < plat.X || pos.X - radius > plat.X + plat.Width) continue;

                float top = plat.Y;
                if (pos.Y + radius > top && pos.Y + radius < top + 40f && vel.Y >= 0)
                {
                    pos.Y = top - radius;
                    vel.Y = 0;
                    grounded = true;
                    lastNormal = new Vec2(0, -1);
                }
            }

            return grounded;
        }

        private static bool ResolveSegment(ref Vec2 pos, ref Vec2 vel, float r, Vec2 s0, Vec2 s1, out Vec2 normalOut)
        {
            normalOut = new Vec2(0, 0);
            Vec2 seg = s1 - s0;
            float lenSq = seg.LengthSq();
            if (lenSq < 1e-6f) return false;

            float t = Math2D.Clamp(Vec2.Dot(pos - s0, seg) / lenSq, 0f, 1f);
            Vec2 cp = s0 + seg * t;

            Vec2 d = pos - cp;
            float distSq = d.LengthSq();
            float rSq = r * r;

            if (distSq >= rSq) return false;

            float dist = (float)Math.Sqrt(distSq);
            if (dist < 1e-4f) dist = 1e-4f;

            Vec2 n = d / dist;
            normalOut = n;

             float pen = r - dist;
            pos += n * pen;

            float vn = Vec2.Dot(vel, n);
            if (vn < 0f)
            {
                float restitution = 0.35f;
                vel -= n * (1f + restitution) * vn;

                 Vec2 tangent = new Vec2(-n.Y, n.X);
                float vt = Vec2.Dot(vel, tangent);
                vel -= tangent * vt * 0.05f;
            }
            return true;
        }

        public bool HeadTouchesWorld(Vec2 headPos, float headRadius)
        {
            for (int i = 0; i < Boundary.Count; i++)
            {
                if (CircleSegment(headPos, headRadius, Boundary[i], Boundary[(i + 1) % Boundary.Count])) return true;
            }

            foreach (var p in Platforms)
            {
                float cx = Math2D.Clamp(headPos.X, p.X, p.X + p.Width);
                float cy = Math2D.Clamp(headPos.Y, p.Y, p.Y + p.Height);
                float dx = headPos.X - cx;
                float dy = headPos.Y - cy;
                if (dx * dx + dy * dy <= headRadius * headRadius) return true;
            }

            return false;
        }
        
          public bool HeadTouchesDeadlyBoundary(Vec2 headPos, float headRadius)
        {
            for (int i = 0; i < Boundary.Count; i++)
            {
                var a = Boundary[i];
                var b = Boundary[(i + 1) % Boundary.Count];

                float mx = (a.X + b.X) * 0.5f;
                float my = (a.Y + b.Y) * 0.5f;

                float dx = b.X - a.X;
                float dy = b.Y - a.Y;

                bool wallish = Math.Abs(dy) > Math.Abs(dx) * 0.6f;
                bool ceilingBand = my < Height * 0.20f;

                if ((wallish || ceilingBand) && CircleSegment(headPos, headRadius, a, b))
                    return true;
            }
            return false;
        }

         public bool HeadTouchesFallSurface(Vec2 headPos, float headRadius)
        {
             foreach (var p in Platforms)
            {
                float cx = Math2D.Clamp(headPos.X, p.X, p.X + p.Width);
                float cy = Math2D.Clamp(headPos.Y, p.Y, p.Y + p.Height);
                float dx = headPos.X - cx;
                float dy = headPos.Y - cy;
                if (dx * dx + dy * dy <= headRadius * headRadius) return true;
            }

             for (int i = 0; i < Boundary.Count; i++)
            {
                var a = Boundary[i];
                var b = Boundary[(i + 1) % Boundary.Count];

                float my = (a.Y + b.Y) * 0.5f;
                float dx = b.X - a.X;
                float dy = b.Y - a.Y;

                bool floorish = Math.Abs(dx) >= Math.Abs(dy) * 0.6f && my > Height * 0.55f;
                if (floorish && CircleSegment(headPos, headRadius, a, b))
                    return true;
            }

            return false;
        }

        public bool TryGetNpcSpawnPoint(float radius, out Vec2 pos)
        {
             if (NpcSpawnZones.Count == 0)
            {
                pos = new Vec2(Width * 0.5f, Height * 0.35f);
                return PointInsideBoundary(pos) && !HeadTouchesDeadlyBoundary(pos, radius);
            }

            for (int attempt = 0; attempt < 30; attempt++)
            {
                var z = NpcSpawnZones[Rng.NextInt(0, NpcSpawnZones.Count)];
                float x = Rng.NextFloat(z.X + radius, z.X + z.Width - radius);
                float y = Rng.NextFloat(z.Y + radius, z.Y + z.Height - radius);
                var p = new Vec2(x, y);

                if (!PointInsideBoundary(p)) continue;
                if (HeadTouchesDeadlyBoundary(p, radius)) continue;

                pos = p;
                return true;
            }

            pos = new Vec2(Width * 0.5f, Height * 0.35f);
            return true;
        }

        private bool PointInsideBoundary(Vec2 p)
        {
             bool inside = false;
            for (int i = 0, j = Boundary.Count - 1; i < Boundary.Count; j = i++)
            {
                var a = Boundary[i];
                var b = Boundary[j];

                bool intersect = ((a.Y > p.Y) != (b.Y > p.Y)) &&
                                 (p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y + 1e-6f) + a.X);
                if (intersect) inside = !inside;
            }
            return inside;
        }



        private static bool CircleSegment(Vec2 c, float r, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            float lenSq = ab.LengthSq();
            if (lenSq < 1e-6f) return (c - a).LengthSq() <= r * r;
            float t = Math2D.Clamp(Vec2.Dot(c - a, ab) / lenSq, 0f, 1f);
            Vec2 p = a + ab * t;
            return (c - p).LengthSq() <= r * r;
        }

        public void Draw(Graphics g, Vec2 cam, float t)
        {
            DrawUtil.FillGradientRect(g, new RectangleF(0, 0, Width, Height), Colors.Bg0, Colors.Bg1);

            using (var pen = new Pen(Color.FromArgb(18, Colors.NeonCyan), 1f))
            {
                float step = 56f;
                for (float y = 0; y < Height; y += step)
                    for (float x = 0; x < Width; x += step)
                        g.DrawRectangle(pen, x, y, step, step);
            }

            using (var path = new GraphicsPath())
            {
                if (Boundary.Count >= 3)
                {
                    var pts = new PointF[Boundary.Count];
                    for (int i = 0; i < Boundary.Count; i++)
                        pts[i] = new PointF(Boundary[i].X + cam.X, Boundary[i].Y + cam.Y);
                    path.AddPolygon(pts);

                    using (var br = new LinearGradientBrush(new RectangleF(0, 0, Width, Height),
                        Color.FromArgb(30, 30, 38), Color.FromArgb(16, 16, 22), LinearGradientMode.Vertical))
                        g.FillPath(br, path);

                    var band = new RectangleF(0, Height * 0.40f + cam.Y * 0.2f, Width, Height * 0.20f);
                    using (var br2 = new LinearGradientBrush(band, Color.FromArgb(28, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), LinearGradientMode.Vertical))
                        g.FillRectangle(br2, band);

                    using (var glow = new Pen(Color.FromArgb(55, Colors.NeonMagenta), 18f) { LineJoin = LineJoin.Round })
                    using (var edge = new Pen(Color.FromArgb(220, Color.White), 4f) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPath(glow, path);
                        g.DrawPath(edge, path);
                    }
                }
            }

            foreach (var p in Platforms)
            {
                var pr = new RectangleF(p.X + cam.X, p.Y + cam.Y, p.Width, p.Height);
                using (var br = new LinearGradientBrush(pr, Color.FromArgb(255, 45, 45, 60), Color.FromArgb(255, 20, 20, 30), LinearGradientMode.Vertical))
                    g.FillRectangle(br, pr);
                DrawUtil.OutlineRect(g, pr, 2f, Color.FromArgb(170, Colors.NeonCyan));
            }

            for (int i = 0; i < 10; i++)
            {
                float x = Width * (0.08f + i * 0.09f);
                float y = Height * 0.16f + (float)Math.Sin(t * 1.3f + i) * 6f;
                DrawUtil.GlowCircle(g, new Vec2(x, y), 8f, (i % 2 == 0) ? Colors.NeonCyan : Colors.NeonMagenta, 0.6f);
            }
        }

        private static List<Vec2> BuildOval(float cx, float cy, float rx, float ry, int steps)
        {
            var pts = new List<Vec2>(steps);
            for (int i = 0; i < steps; i++)
            {
                float a = (i / (float)steps) * 2f * Math2D.Pi;
                pts.Add(new Vec2(cx + (float)Math.Cos(-a) * rx, cy + (float)Math.Sin(-a) * ry));
            }
            return pts;
        }

        private static List<Vec2> BuildStadiumWithHump(float cx, float cy, float rx, float ry, float humpHeight, float humpWidth, int steps)
        {
            var pts = BuildOval(cx, cy, rx, ry, steps);
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                float yNorm = (p.Y - (cy + ry * 0.65f)) / (ry * 0.35f);
                if (yNorm > 0f)
                {
                    float xNorm = (p.X - cx) / humpWidth;
                    float k = Math2D.Clamp(1f - Math.Abs(xNorm), 0f, 1f);
                    float push = humpHeight * (k * k) * Math2D.Clamp(yNorm, 0f, 1f);
                    pts[i] = new Vec2(p.X, p.Y - push);
                }
            }
            return pts;
        }

        private static List<Vec2> BuildHourglass(float cx, float cy, float rx, float ry, float pinch, int steps)
        {
            var pts = BuildOval(cx, cy, rx, ry, steps);

            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                float dy = (p.Y - cy) / (ry * 0.55f);
                float k = Math2D.Clamp(1f - Math.Abs(dy), 0f, 1f);
                float sign = (p.X < cx) ? 1f : -1f;
                pts[i] = new Vec2(p.X + sign * pinch * k, p.Y);
            }

            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                float yNorm = (p.Y - (cy + ry * 0.6f)) / (ry * 0.4f);
                if (yNorm > 0f)
                {
                    float xNorm = (p.X - cx) / (rx * 0.38f);
                    float k = Math2D.Clamp(1f - xNorm * xNorm, 0f, 1f);
                    pts[i] = new Vec2(p.X, p.Y - (ry * 0.08f) * k * Math2D.Clamp(yNorm, 0f, 1f));
                }
            }

            return pts;
        }

        private static List<Vec2> BuildDoubleBowl(float cx, float cy, float rx, float ry, int steps)
        {
            var pts = BuildOval(cx, cy, rx, ry, steps);
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                float dx = (p.X - cx) / rx;
                float dy = (p.Y - cy) / ry;

                float side = Math.Abs(dx);
                float mid = Math2D.Clamp(1f - Math.Abs(dy), 0f, 1f);
                float bowlK = Math2D.Clamp((side - 0.55f) / 0.35f, 0f, 1f) * mid;
                pts[i] = new Vec2(p.X, p.Y + (ry * 0.08f) * (bowlK * bowlK));

                float bottom = Math2D.Clamp((dy - 0.45f) / 0.55f, 0f, 1f);
                float centerK = Math2D.Clamp(1f - (dx * dx) / 0.16f, 0f, 1f);
                pts[i] = new Vec2(pts[i].X, pts[i].Y - (ry * 0.10f) * centerK * bottom);
            }
            return pts;
        }
    }
}
