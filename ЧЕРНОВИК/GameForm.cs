using System;
using System.Drawing;
using System.Windows.Forms;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush
{
    public sealed class GameForm : Form
    {
        private readonly Timer _timer;
        private readonly Game _game;

        public GameForm()
        {
            Text = "DriveAheadBossRush";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            DoubleBuffered = true;
            KeyPreview = true;

            _game = new Game();
            _game.Initialize(this);

            _timer = new Timer();
            _timer.Interval = 16; // ~60fps
            _timer.Tick += (s, e) =>
            {
                _game.Tick();
                Invalidate();
            };
            _timer.Start();

            KeyDown += (s, e) => Input.KeyDown(e.KeyCode);
            KeyUp += (s, e) => Input.KeyUp(e.KeyCode);

            Cursor.Hide();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

            _game.Render(e.Graphics, ClientRectangle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Stop();
                _timer?.Dispose();
                _game?.Dispose();
                Cursor.Show();
            }
            base.Dispose(disposing);
        }
    }
}
