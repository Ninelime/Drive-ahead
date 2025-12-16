using System.Drawing;
using System.Drawing.Drawing2D;

namespace DriveAheadBossRush.Core
{
    public static class DrawUtil
    {
        public static void FillGradientRect(Graphics g, RectangleF r, Color a, Color b)
        {
            using (var br = new LinearGradientBrush(r, a, b, LinearGradientMode.Vertical))
                g.FillRectangle(br, r);
        }

        public static void OutlineRect(Graphics g, RectangleF r, float w, Color c)
        {
            using (var p = new Pen(c, w))
                g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        public static void GlowCircle(Graphics g, Vec2 c, float radius, Color color, float alpha)
        {
            int a = (int)(alpha * 255);
            if (a < 0) a = 0;
            if (a > 255) a = 255;

            using (var br = new SolidBrush(Color.FromArgb(a, color)))
                g.FillEllipse(br, c.X - radius, c.Y - radius, radius * 2, radius * 2);

            using (var br2 = new SolidBrush(Color.FromArgb((int)(a * 0.35f), color)))
                g.FillEllipse(br2, c.X - radius * 1.6f, c.Y - radius * 1.6f, radius * 3.2f, radius * 3.2f);
        }

        public static void DrawShadowText(Graphics g, string s, Font f, Vec2 pos, Color c, float shadow)
        {
            using (var b0 = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            using (var b1 = new SolidBrush(c))
            {
                g.DrawString(s, f, b0, pos.X + shadow, pos.Y + shadow);
                g.DrawString(s, f, b1, pos.X, pos.Y);
            }
        }

        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundedRect(Graphics g, RectangleF r, float radius, Color a, Color b)
        {
            using (var path = RoundedRect(r, radius))
            using (var br = new LinearGradientBrush(r, a, b, LinearGradientMode.Vertical))
                g.FillPath(br, path);
        }

        public static void DrawRoundedRect(Graphics g, RectangleF r, float radius, Color c, float w)
        {
            using (var path = RoundedRect(r, radius))
            using (var p = new Pen(c, w) { LineJoin = LineJoin.Round })
                g.DrawPath(p, path);
        }
    }
}
