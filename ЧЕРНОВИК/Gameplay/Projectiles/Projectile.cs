using System.Drawing;
using DriveAheadBossRush.Core;

namespace DriveAheadBossRush.Gameplay.Projectiles
{
    public abstract class Projectile
    {
        public bool Alive = true;
        public abstract void Update(float dt, Game game);
        public abstract void Draw(Graphics g, Vec2 cam);
    }
}
