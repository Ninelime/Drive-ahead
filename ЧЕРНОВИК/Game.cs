using DriveAheadBossRush.Core;
using DriveAheadBossRush.Gameplay;
using DriveAheadBossRush.Gameplay.Particles;
using DriveAheadBossRush.Gameplay.Projectiles;
using DriveAheadBossRush.Persistence;
using DriveAheadBossRush.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DriveAheadBossRush
{
    public enum HeadLethalType
    {
        Fall,
        CarHit,
        Boundary,
        Laser
    }

    public struct HeadDeathEvent
    {
        public Gameplay.Car Victim;
        public HeadLethalType Type;
    }

    public sealed class Game : IDisposable
    {
        public GameState State { get; private set; } = GameState.Menu;

        public float Gravity = 1350f;

        public Arena Arena { get; private set; }
        public PlayerCar Player { get; private set; }
        public BossCar Boss { get; private set; }

        public readonly List<NPC> Npcs = new List<NPC>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<Particle> Particles = new List<Particle>();

        public readonly Camera2D Camera = new Camera2D();

        private readonly Stopwatch _clock = new Stopwatch();
        private float _lastTime;

        private bool _laserHitPlayerThisFrame;

        private Rectangle _viewport;

        private float _spawnGraceTimer;
        private float _noDeathTimer = 0f;
        private bool _lavaActive = false;
        private float _lavaY = 0f;

        private const float LavaNoDeathDelay = 3f;  
        private const float LavaStartOffset = 140f;   
        private const float LavaRiseSpeed = 85f;      

        private readonly MenuScreen _menu = new MenuScreen();
        private readonly BossSelectScreen _bossSelect = new BossSelectScreen();
        private readonly GarageScreen _garage = new GarageScreen();
        private readonly GameOverScreen _gameOver = new GameOverScreen();

        private readonly List<HeadDeathEvent> _pendingHeadDeaths = new List<HeadDeathEvent>();

        private SaveData _save;
        private BossType _currentBoss;
        private string _subtitle = "";

        private const float FallKillSpeed = 320f; // downward speed threshold for "fall on head"
        private readonly Dictionary<Car, HeadContactState> _headState = new Dictionary<Car, HeadContactState>();
        private readonly Dictionary<Car, float> _preResolveVelY = new Dictionary<Car, float>();

        private enum LethalType { Fall, CarHit, Boundary, Laser }

        private struct HeadContactState
        {
            public bool TouchMap;
            public bool TouchBoundary;
            public bool TouchAnyCar;
        }

        public void Initialize(Form form)
        {
            _save = SaveSystem.Load();
            HookScreens(form);
            _clock.Start();
        }

        private void HookScreens(Form form)
        {
            _menu.OnStart = () => State = GameState.BossSelect;
            _menu.OnGarage = () => State = GameState.Garage;
            _menu.OnReset = () => { SaveSystem.Reset(); _save = SaveData.Default(); };
            _menu.OnExit = () => form.Close();

            _bossSelect.OnBack = () => State = GameState.Menu;
            _bossSelect.OnPick = (b) => { _currentBoss = b; StartFight(b); };

            _garage.OnBack = () => State = GameState.Menu;
            _garage.OnSaveChanged = (s) => { _save = s; SaveSystem.Save(_save); };

            _gameOver.OnMenu = () => State = GameState.Menu;
            _gameOver.OnRetry = () => StartFight(_currentBoss);
        }

        public void Tick()
        {
            float now = (float)_clock.Elapsed.TotalSeconds;
            float dt = now - _lastTime;
            _lastTime = now;
            dt = Math2D.Clamp(dt, 0f, 0.05f);

            switch (State)
            {
                case GameState.Menu:
                    _menu.Update(dt);
                    break;
                case GameState.BossSelect:
                    _bossSelect.Update(dt);
                    break;
                case GameState.Garage:
                    _garage.Update(dt, _save);
                    break;
                case GameState.Playing:
                    UpdatePlaying(dt);
                    break;
                case GameState.GameOver:
                    _gameOver.Update(dt);
                    break;
            }

            Input.BeginFrame();
        }

        private void StartFight(BossType type)
        {
            _spawnGraceTimer = 0.35f;
            State = GameState.Playing;

            Npcs.Clear();
            Projectiles.Clear();
            Particles.Clear();
            _pendingHeadDeaths.Clear();
            _headState.Clear();
            _preResolveVelY.Clear();

            float w = _viewport.Width > 0 ? _viewport.Width : Screen.PrimaryScreen.Bounds.Width;
            float h = _viewport.Height > 0 ? _viewport.Height : Screen.PrimaryScreen.Bounds.Height;

            Arena = type == BossType.Laser ? Arena.CreateLaserArena(w, h) :
                    type == BossType.Mine ? Arena.CreateMineArena(w, h) :
                    Arena.CreateSpawnerArena(w, h);

            Player = new PlayerCar();
            Boss = new BossCar(type);

            ApplyUpgrades(Player, _save);

             Boss.ArmorCharges = 1 + (_save.BossClears / 3);

             float inv = _save.WheelsLevel + _save.BumperLevel + _save.NitroLevel + _save.ArmorLevel;
            float scale = 1f + 0.05f * inv;
            Boss.MaxSpeed *= Math2D.Clamp(scale, 1f, 1.30f);
            Boss.MoveAccel *= Math2D.Clamp(scale, 1f, 1.30f);

            Player.Pos = new Vec2(w * 0.32f, h * 0.23f);
            Boss.Pos = new Vec2(w * 0.73f, h * 0.23f);
            Player.Vel = new Vec2(60f, 0);
            Boss.Vel = new Vec2(-60f, 0);

            Camera.ShakeStrength = 0;
            Camera.ShakeTime = 0;
            Camera.Position = new Vec2(0, 0);

            _noDeathTimer = 0f;
            _lavaActive = false;
            _lavaY = 0f;

            _subtitle = "";
        }

        private void ApplyUpgrades(PlayerCar p, SaveData s)
        {
            p.MaxSpeed = 340f + 28f * s.WheelsLevel;
            p.MoveAccel = 820f + 60f * s.WheelsLevel;
            p.Grip = 0.90f + 0.012f * s.WheelsLevel;
            p.JumpImpulse = 480f + 26f * s.WheelsLevel;
            p.WheelR = 16f + 1.0f * s.WheelsLevel;

            p.BumperPower = 1.0f + 0.18f * s.BumperLevel;
            p.NitroStrength = s.NitroLevel;

             p.ArmorCharges = s.ArmorLevel;

            p.Mass = 1.0f + 0.05f * s.ArmorLevel + 0.04f * s.BumperLevel;
        }

             public void RegisterHeadLethalEvent(Gameplay.Car victim, HeadLethalType type)
        {
            if (victim == null || !victim.Alive)
                return;

            if (type == HeadLethalType.Laser && victim == Player)
            {
                _laserHitPlayerThisFrame = true;
            }
        }


        private void UpdatePlaying(float dt)
        {
               if (_spawnGraceTimer > 0f)
                _spawnGraceTimer -= dt;

               if (_spawnGraceTimer <= 0f)
            {
                if (!_lavaActive)
                {
                    _noDeathTimer += dt;
                    if (_noDeathTimer >= LavaNoDeathDelay)
                    {
                        _lavaActive = true;
                        _lavaY = Arena.Height + LavaStartOffset;
                    }
                }
                else
                {
                    _lavaY -= LavaRiseSpeed * dt;
                }
            }

               _pendingHeadDeaths.Clear();

            if (Input.Pressed(Keys.Escape))
            {
                State = GameState.Menu;
                SaveSystem.Save(_save);
                return;
            }

               CachePreResolveVelY(Player);
            CachePreResolveVelY(Boss);
            for (int i = 0; i < Npcs.Count; i++)
                CachePreResolveVelY(Npcs[i]);

               float move = 0f;
            if (Input.Down(Keys.Left) || Input.Down(Keys.A)) move -= 1f;
            if (Input.Down(Keys.Right) || Input.Down(Keys.D)) move += 1f;

            if (Player != null && Player.Alive)
            {
                if (move != 0f)
                    Player.ApplyDrive(move, dt);

                if (Input.Pressed(Keys.Up) || Input.Pressed(Keys.W))
                    Player.TryJump();

                if (Input.Pressed(Keys.Space))
                {
                    float dir = move;
                    if (dir == 0f && Boss != null)
                        dir = (Boss.Pos.X > Player.Pos.X) ? 1f : -1f;

                    Player.TryNitro(dir);
                    Camera.AddShake(2.2f, 0.11f);
                }
            }

               if (Boss != null) Boss.Update(dt, this);
            if (Player != null) Player.Update(dt, this);

            for (int i = Npcs.Count - 1; i >= 0; i--)
            {
                Npcs[i].Update(dt, this);
                if (!Npcs[i].Alive)
                    Npcs.RemoveAt(i);
            }

            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                Projectiles[i].Update(dt, this);
                if (!Projectiles[i].Alive)
                    Projectiles.RemoveAt(i);
            }

            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                Particles[i].Update(dt);
                if (!Particles[i].Alive)
                    Particles.RemoveAt(i);
            }

               HandleCarBodyCollision(Player, Boss);
            for (int i = 0; i < Npcs.Count; i++)
                HandleCarBodyCollision(Player, Npcs[i]);
            for (int i = 0; i < Npcs.Count; i++)
                HandleCarBodyCollision(Boss, Npcs[i]);

   
               if (_lavaActive)
            {
                bool playerDeadByLava =
                    Player != null && Player.Alive &&
                    (Player.HeadWorld.Y + Player.HeadRadius > _lavaY);

                bool bossDeadByLava =
                    Boss != null && Boss.Alive &&
                    (Boss.HeadWorld.Y + Boss.HeadRadius > _lavaY);

                if (playerDeadByLava && bossDeadByLava)
                {
                    EndFightDraw();
                    return;
                }
                if (playerDeadByLava)
                {
                    EndFight(playerWon: false, reason: LethalType.Fall);
                    return;
                }
                if (bossDeadByLava)
                {
                    EndFight(playerWon: true, reason: LethalType.Fall);
                    return;
                }
            }

               LethalType? playerLethal = null;

            if (_laserHitPlayerThisFrame)
                playerLethal = LethalType.Laser;
            else
                playerLethal = CollectLethal(Player);

            if (playerLethal.HasValue)
                playerLethal = ApplyArmor(Player, playerLethal.Value);

            if (playerLethal.HasValue)
            {
                 _noDeathTimer = 0f;
                _lavaActive = false;

                EndFight(playerWon: false, reason: playerLethal.Value);
                return;
            }

               LethalType? bossLethal = CollectLethal(Boss);

            if (bossLethal.HasValue)
                bossLethal = ApplyArmor(Boss, bossLethal.Value);

            if (bossLethal.HasValue)
            {
                _noDeathTimer = 0f;
                _lavaActive = false;

                EndFight(playerWon: true, reason: bossLethal.Value);
                return;
            }

               for (int i = Npcs.Count - 1; i >= 0; i--)
            {
                var npc = Npcs[i];
                var ev = CollectLethal(npc);

                if (!ev.HasValue)
                    continue;

                ev = ApplyArmor(npc, ev.Value);
                if (ev.HasValue)
                {
                    KillNpc(npc, ev.Value);
                    Npcs.RemoveAt(i);

                     _noDeathTimer = 0f;
                }
            }

            _laserHitPlayerThisFrame = false;

               Camera.Position = Camera.GetShakeOffset(dt);
        }

        private void CachePreResolveVelY(Car car)
        {
            if (car == null) return;
            _preResolveVelY[car] = car.Vel.Y;
        }

        private float GetPreResolveVelY(Car car)
        {
            float v;
            if (car != null && _preResolveVelY.TryGetValue(car, out v)) return v;
            return 0f;
        }

        private void HandleCarBodyCollision(Car a, Car b)
        {
            if (a == null || b == null || !a.Alive || !b.Alive)
                return;

            float ar = a.WorldRadius * 0.82f;
            float br = b.WorldRadius * 0.82f;

            Vec2 d = b.Pos - a.Pos;
            float dist = d.Length();
            float min = ar + br;

            if (dist >= min || dist <= 0.001f)
                return;

             Vec2 n = d / dist;
            float penetration = min - dist;

            a.Pos -= n * (penetration * 0.5f);
            b.Pos += n * (penetration * 0.5f);

             Vec2 rv = b.Vel - a.Vel;
            float vn = Vec2.Dot(rv, n);

             if (vn >= 0f)
                return;

             float restitution = 0.55f;
            float j = -(1f + restitution) * vn;

            float invMassSum = (1f / a.Mass) + (1f / b.Mass);
            j /= invMassSum;

            float bumper = 0.55f * (a.BumperPower + b.BumperPower);
            j *= (1f + 0.10f * bumper);

            Vec2 impulse = n * j;
            a.Vel -= impulse * (1f / a.Mass);
            b.Vel += impulse * (1f / b.Mass);

             a.AngVel += (-n.X) * 0.9f * (1f + bumper) * 0.02f;
            b.AngVel += (n.X) * 0.9f * (1f + bumper) * 0.02f;

             float impact = Math.Abs(j);

             if (impact > 300f)
            {
                TryBreakArmor(a);
                TryBreakArmor(b);
            }

             Camera.AddShake(
                Math.Min(10f, 2.0f + impact * 0.0023f),
                0.10f
            );

            SpawnImpactParticles(
                (a.Pos + b.Pos) * 0.5f,
                n,
                impact
            );
        }


        private void TryBreakArmor(Car car)
        {
            if (car == null || !car.Alive)
                return;

            if (car.ArmorCharges > 0)
            {
                car.TryConsumeArmor();
                Camera.AddShake(6f, 0.12f);

                for (int i = 0; i < 14; i++)
                    Particles.Add(
                        Particle.Spark(car.HeadWorld, Colors.NeonCyan)
                    );
            }
        }


 
        private LethalType? CollectLethal(Car car)
        {
            if (_spawnGraceTimer > 0f)
                return null;
            if (car == null || !car.Alive) return null;

            HeadContactState prev;
            _headState.TryGetValue(car, out prev);

            HeadContactState cur = new HeadContactState();
            cur.TouchMap = HeadTouchesMap(car);
            cur.TouchBoundary = HeadTouchesBoundary(car);
            cur.TouchAnyCar = HeadTouchesAnyCar(car);

            _headState[car] = cur;

             if (!prev.TouchBoundary && cur.TouchBoundary)
                return LethalType.Boundary;

            if (!prev.TouchAnyCar && cur.TouchAnyCar)
                return LethalType.CarHit;

            if (!prev.TouchMap && cur.TouchMap)
            {
                float vy = GetPreResolveVelY(car);
                if (vy < -FallKillSpeed)
                    return LethalType.Fall;
            }

            return null;
        }
        private bool HeadTouchesAnyCar(Car victim)
        {
            if (victim == null) return false;

             var cars = new List<Car>();
            if (Player != null && Player != victim && Player.Alive) cars.Add(Player);
            if (Boss != null && Boss != victim && Boss.Alive) cars.Add(Boss);
            cars.AddRange(Npcs.Where(n => n != victim && n.Alive));

            foreach (var other in cars)
            {
                 Vec2 headDist = victim.HeadWorld - other.HeadWorld;
                float minDist = victim.HeadRadius + other.HeadRadius;

                if (headDist.LengthSq() <= minDist * minDist)
                    return true;

                  float otherHalfWidth = other.BodyW * 0.5f;
                float otherHalfHeight = other.BodyH * 0.5f + other.WheelR * 0.9f;

                 Vec2 localHead = Vec2.Rotate(victim.HeadWorld - other.Pos, -other.Angle);

                  float expandedWidth = otherHalfWidth + victim.HeadRadius;
                float expandedHeight = otherHalfHeight + victim.HeadRadius;

                if (Math.Abs(localHead.X) <= expandedWidth &&
                    Math.Abs(localHead.Y) <= expandedHeight)
                    return true;
            }

            return false;
        }

        private LethalType? ApplyArmor(Car car, LethalType ev)
        {
            if (car == null || !car.Alive) return null;

            if (car.ArmorCharges > 0)
            {
                car.TryConsumeArmor();
                Camera.AddShake(6f, 0.14f);
                for (int i = 0; i < 18; i++) Particles.Add(Particle.Spark(car.HeadWorld, Colors.NeonCyan));

                 return null;
            }

            return ev;
        }

        private bool HeadTouchesMap(Car car)
        {
             return Arena != null && Arena.HeadTouchesWorld(car.HeadWorld, car.HeadRadius);
        }

        private bool HeadTouchesBoundary(Car car)
        {
            if (Arena == null) return false;
             var c = car.HeadWorld;
            float r = car.HeadRadius;
            var pts = Arena.Boundary;
            for (int i = 0; i < pts.Count; i++)
            {
                if (CircleSegment(c, r, pts[i], pts[(i + 1) % pts.Count])) return true;
            }
            return false;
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

         public bool TryGetNpcSpawnPoint(out Vec2 p)
        {
            p = new Vec2(Arena.Width * 0.5f, Arena.Height * 0.25f);
            if (Arena == null || Arena.Boundary.Count < 3) return false;

             RectangleF[] zones =
            {
                new RectangleF(Arena.Width * 0.08f, Arena.Height * 0.18f, Arena.Width * 0.18f, Arena.Height * 0.22f),
                new RectangleF(Arena.Width * 0.74f, Arena.Height * 0.18f, Arena.Width * 0.18f, Arena.Height * 0.22f),
                new RectangleF(Arena.Width * 0.40f, Arena.Height * 0.18f, Arena.Width * 0.20f, Arena.Height * 0.22f),
            };

            for (int attempt = 0; attempt < 20; attempt++)
            {
                var z = zones[Rng.NextInt(0, zones.Length)];
                float x = Rng.NextFloat(z.Left + 30f, z.Right - 30f);
                float y = Rng.NextFloat(z.Top + 30f, z.Bottom - 30f);
                var cand = new Vec2(x, y);

                if (PointInPolygon(cand, Arena.Boundary))
                {
                     if (!HeadTouchesBoundaryTemp(cand, 14f))
                    {
                        p = cand;
                        return true;
                    }
                }
            }
            return false;
        }

        private bool HeadTouchesBoundaryTemp(Vec2 center, float r)
        {
            var pts = Arena.Boundary;
            for (int i = 0; i < pts.Count; i++)
                if (CircleSegment(center, r, pts[i], pts[(i + 1) % pts.Count])) return true;
            return false;
        }

        private static bool PointInPolygon(Vec2 p, List<Vec2> poly)
        {
             bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                var a = poly[i];
                var b = poly[j];
                bool intersect = ((a.Y > p.Y) != (b.Y > p.Y)) &&
                                 (p.X < (b.X - a.X) * (p.Y - a.Y) / ((b.Y - a.Y) == 0 ? 0.0001f : (b.Y - a.Y)) + a.X);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        private void KillNpc(NPC npc, LethalType reason)
        {
            npc.Alive = false;
            Camera.AddShake(8f, 0.18f);
            for (int i = 0; i < 28; i++) Particles.Add(Particle.Spark(npc.HeadWorld, Colors.NeonGreen));
        }

        private void EndFight(bool playerWon, LethalType reason)
        {
             switch (reason)
            {
                case LethalType.Boundary: _subtitle = "Head hit the arena boundary."; break;
                case LethalType.CarHit: _subtitle = "Head impact: car hit."; break;
                case LethalType.Fall: _subtitle = "Fell on the head."; break;
                case LethalType.Laser: _subtitle = "Laser headshot."; break;
                default: _subtitle = ""; break;
            }

            int earned = playerWon ? (120 + 30 * _save.BossClears) : 25;
            _save.Money += earned;
            if (playerWon) _save.BossClears += 1;
            SaveSystem.Save(_save);

            _gameOver.PlayerWon = playerWon;
            _gameOver.Earned = earned;
            State = GameState.GameOver;

             Vec2 p = playerWon ? (Boss != null ? Boss.HeadWorld : Player.HeadWorld) : (Player != null ? Player.HeadWorld : new Vec2(0, 0));
            for (int i = 0; i < 70; i++)
            {
                Particles.Add(new Particle
                {
                    Pos = p + new Vec2(Rng.NextFloat(-10, 10), Rng.NextFloat(-10, 10)),
                    Vel = new Vec2(Rng.NextFloat(-1, 1), Rng.NextFloat(-1, 1)).Normalized() * Rng.NextFloat(80, 760),
                    Life = 0.55f + Rng.NextFloat(0, 0.6f),
                    MaxLife = 1.1f,
                    Size = Rng.NextFloat(2, 7),
                    Color = playerWon ? Colors.NeonGreen : Colors.Danger
                });
            }
            Camera.AddShake(14f, 0.25f);
        }

        public void DefeatPlayerByMeteor()
        {
             EndFight(playerWon: false, reason: LethalType.Fall);
        }

        private void EndFightDraw()
        {
            _subtitle = "DRAW (simultaneous head death).";
            int earned = 40;
            _save.Money += earned;
            SaveSystem.Save(_save);

            _gameOver.PlayerWon = false;
            _gameOver.Earned = earned;
            State = GameState.GameOver;

            var p = Player != null ? Player.HeadWorld : new Vec2(0, 0);
            for (int i = 0; i < 80; i++)
            {
                Particles.Add(new Particle
                {
                    Pos = p + new Vec2(Rng.NextFloat(-10, 10), Rng.NextFloat(-10, 10)),
                    Vel = new Vec2(Rng.NextFloat(-1, 1), Rng.NextFloat(-1, 1)).Normalized() * Rng.NextFloat(120, 820),
                    Life = 0.6f + Rng.NextFloat(0, 0.6f),
                    MaxLife = 1.2f,
                    Size = Rng.NextFloat(2, 8),
                    Color = Colors.NeonMagenta
                });
            }
            Camera.AddShake(14f, 0.25f);
        }

        private void SpawnImpactParticles(Vec2 pos, Vec2 normal, float energy)
        {
            int count = (int)Math2D.Clamp(12 + energy * 0.02f, 12, 40);
            for (int i = 0; i < count; i++)
            {
                var dir = (normal + new Vec2(Rng.NextFloat(-0.6f, 0.6f), Rng.NextFloat(-0.6f, 0.6f))).Normalized();
                Particles.Add(new Particle
                {
                    Pos = pos + new Vec2(Rng.NextFloat(-10, 10), Rng.NextFloat(-10, 10)),
                    Vel = dir * Rng.NextFloat(120, 720),
                    Life = 0.35f + Rng.NextFloat(0, 0.35f),
                    MaxLife = 0.75f,
                    Size = Rng.NextFloat(2, 7),
                    Color = Rng.Chance(0.55f) ? Colors.NeonCyan : Colors.NeonYellow
                });
            }
        }

        public void Render(Graphics g, Rectangle viewport)
        {
            _viewport = viewport;

               if (State == GameState.Menu)
            {
                _menu.Draw(g, viewport, _save.Money, _save.BossClears);
                return;
            }
            if (State == GameState.BossSelect)
            {
                _bossSelect.Draw(g, viewport);
                return;
            }
            if (State == GameState.Garage)
            {
                _garage.Draw(g, viewport, _save);
                return;
            }
            if (State == GameState.GameOver)
            {
                _gameOver.Draw(g, viewport, _subtitle);
                return;
            }

            var cam = Camera.Position;

               Arena.Draw(g, cam, (float)_clock.Elapsed.TotalSeconds);

               if (_lavaActive)
            {
                float y = _lavaY + cam.Y;

                 using (var br = new SolidBrush(Color.FromArgb(200, 180, 40, 20)))
                {
                    g.FillRectangle(br, 0f, y, Arena.Width, Arena.Height);
                }

                 using (var pen = new Pen(Color.FromArgb(230, 255, 120, 60), 3f))
                {
                    g.DrawLine(pen, 0f, y, Arena.Width, y);
                }

                 using (var glow = new SolidBrush(Color.FromArgb(60, 255, 90, 40)))
                {
                    g.FillRectangle(glow, 0f, y - 6f, Arena.Width, 6f);
                }
            }


               for (int i = 0; i < Projectiles.Count; i++)
                Projectiles[i].Draw(g, cam);

               if (Boss != null) Boss.Draw(g, cam);
            for (int i = 0; i < Npcs.Count; i++) Npcs[i].Draw(g, cam);
            if (Player != null) Player.Draw(g, cam);

               for (int i = 0; i < Particles.Count; i++)
                Particles[i].Draw(g, cam);

               DrawHud(g, viewport);
        }


        private void DrawHud(Graphics g, Rectangle viewport)
        {
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (var f2 = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            {
                string bossName = _currentBoss.ToString().ToUpperInvariant() + " BOSS";
                DrawUtil.DrawShadowText(g, bossName, f, new Vec2(26, 22), Colors.Text, 2f);
                DrawUtil.DrawShadowText(g, $"Money: {_save.Money}", f, new Vec2(26, 44), Colors.NeonYellow, 2f);

                if (Player != null)
                {
                    float x = 26, y = 74, w = 220, h = 12;
                    using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillRectangle(b, x, y, w, h);
                    float fill = Player.NitroCharge;
                    using (var b = new SolidBrush(Color.FromArgb(200, Colors.NeonCyan))) g.FillRectangle(b, x, y, w * fill, h);
                    using (var p = new Pen(Color.FromArgb(170, Color.White), 2f)) g.DrawRectangle(p, x, y, w, h);
                    DrawUtil.DrawShadowText(g, "NITRO", f2, new Vec2(x + w + 10, y - 4), Colors.MutedText, 2f);
                }

                DrawUtil.DrawShadowText(g, "ESC: Menu", f2, new Vec2(viewport.Width - 120, 22), Colors.MutedText, 2f);
            }
        }

        public void Dispose()
        {
            SaveSystem.Save(_save);
        }
    }
}
