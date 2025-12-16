using System.Drawing;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay.Projectiles
{
    public sealed class Meteor : Projectile
    {
        private Vec2 _pos;
        private float _speed;

        public Meteor(Vec2 start, float speed)
        {
            _pos = start;
            _speed = speed;
        }

        public override void Update(float dt, Game game)
        {
            _pos.Y += _speed * dt;
 
            if (game.Player != null && game.Player.Alive)
            {
                float r = game.Player.HeadRadius + 18f;
                if ((_pos - game.Player.HeadWorld).LengthSq() <= r * r)
                {
                    game.DefeatPlayerByMeteor();
                    Alive = false;
                    return;
                }
            }

            if (_pos.Y > game.Arena.Height + 60f)
                Alive = false;
        }

        public override void Draw(Graphics g, Vec2 cam)
        {
            float x = _pos.X + cam.X;
            float y = _pos.Y + cam.Y;
            float r = 14f;

             using (var glow = new SolidBrush(Color.FromArgb(90, 255, 120, 40)))
            {
                g.FillEllipse(
                    glow,
                    x - r * 1.6f,
                    y - r * 1.6f,
                    r * 3.2f,
                    r * 3.2f
                );
            }

             using (var flame = new SolidBrush(Color.FromArgb(160, 255, 80, 20)))
            {
                g.FillEllipse(
                    flame,
                    x - r * 1.2f,
                    y - r * 1.2f,
                    r * 2.4f,
                    r * 2.4f
                );
            }

             g.FillEllipse(
                Brushes.OrangeRed,
                x - r,
                y - r,
                r * 2,
                r * 2
            );

             using (var core = new SolidBrush(Color.FromArgb(200, 255, 200, 120)))
            {
                g.FillEllipse(
                    core,
                    x - r * 0.4f,
                    y - r * 0.4f,
                    r * 0.8f,
                    r * 0.8f
                );
            }
        }

    }
}
