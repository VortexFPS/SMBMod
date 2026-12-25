using System.Numerics;
using System.Runtime.CompilerServices;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Champions;

/// <summary>
/// The powers Kirby copies from swallowed monsters, plugged into <see cref="Star.Abilities"/>. In the Quake mod each one lives
/// in the source file of its monster (common/monsters/monster/*.qc, "kirby power").
/// </summary>
public static class KirbyAbilities
{
    private sealed class Moves
    {
        public Move Now;
        public float Until, NextStep, Charge, FieldUntil;
        public bool AirUsed, WasFiring;
        public int Slices;
        public Entity? Cauldron, Platform;
        public readonly Dictionary<Entity, float> Hits = [];

        /// <summary>True once per victim in the given time.</summary>
        public bool May(Entity e, float again)
        {
            if (Hits.TryGetValue(e, out float next) && Qc.Time < next) return false;
            Hits[e] = Qc.Time + again;
            return true;
        }

        public void Begin(Move move, float seconds)
        {
            Now = move;
            Until = Qc.Time + seconds;
            NextStep = 0f;
            Hits.Clear();
        }
    }

    private enum Move { None, Slam, Uppercut, DownZap }

    private static readonly ConditionalWeakTable<Entity, Moves> Table = new();
    private static readonly List<string> Installed = [];
    private static QuakeChampionsModule? _module;

    private static string Cause => Qc.DeathTypeOf(QuakeWeaponId.Star);

    /// <summary>The monsters a power can be copied from, each with its power.</summary>
    public static IReadOnlyList<string> Monsters => Installed;

    public static void Install(QuakeChampionsModule module)
    {
        Uninstall();
        _module = module;
        Add(Amalgam, "amalgam");
        Add(Bender, "bender");
        Add(Crash, "boil", "sploder", "blister", "creeper", "spawn", "tarbaby");
        Add(Cheddar, "cheddar_goblin");
        Add(Dragon, "chthon", "boss", "firetopboss");
        Add(Cook, "cook");
        Add(Kangaroo, "kangaroo");
        Add(Sword, "knight", "dark_knight", "dknight", "fury_knight", "dfury", "hell_knight", "hknight", "phantom_swordsman", "phantom", "sword");
        Add(Bomb, "ogre", "ogre_marksman", "hogre");
        Add(Spark, "shambler");
        Add(Whip, "vore", "shalrath");
        Add((c, fire) => Become(c, fire, QuakeChampionId.Floyd, 200f), "floyd");
        Add((c, fire) => Become(c, fire, QuakeChampionId.Kiwi, 120f), "kiwi");
    }

    public static void Uninstall()
    {
        foreach (string name in Installed) Star.Abilities.Remove(name);
        Installed.Clear();
        Table.Clear();
        _module = null;
    }

    private static void Add(Action<WeaponContext, bool> power, params string[] monsters)
    {
        foreach (string monster in monsters)
        {
            string name = "monster_" + monster;
            Star.Abilities[name] = power;
            Installed.Add(name);
        }
    }

    // ---- helpers ---------------------------------------------------------------------------------------------------------

    private static Moves Of(WeaponContext c) => Table.GetValue(c.Actor, static _ => new Moves());
    private static float Pitch(Entity e) => MathF.IEEERemainder(Qc.ViewAngles(e).X, 360f);
    private static bool LooksDown(Entity e) => Pitch(e) is >= 55f and <= 110f;
    private static bool LooksUp(Entity e) => Pitch(e) is >= -110f and <= -55f;
    private static bool InAir(Entity e) => !QuakeGame.OnGround(e) && e.WaterLevel <= 1;
    private static Vector3 Forward(Entity e) => Axes.From(Qc.ViewAngles(e) with { X = 0f }).F;
    private static void Say(Entity e, string sample) => Qc.Sound(e, SoundChannel.Weapon, sample);
    private static bool Foe(Entity it, Entity actor) => ChampionTools.Foe(it, actor);

    private static T Track<T>(T e) where T : Entity
    {
        _module?.Track(e);
        return e;
    }

    private static Entity Launch(Shot shot) => Track(QuakeProjectileManager.Launch(shot));

    /// <summary>Starts an attack when it may: ends the puffed up state like every other shot does.</summary>
    private static bool Starts(WeaponContext c, bool fire)
    {
        if (!fire || !c.Ready || c.Busy) return false;
        c.Actor.Smb().Kirby.Flying = false;
        return true;
    }

    private static Shot Shoot(WeaponContext c, Vector3 origin, Vector3 velocity, string className)
        => new(c.Actor, QuakeWeaponId.Star, origin, velocity) { ClassName = className };

    private static Entity Prop(string className, string model, Vector3 origin, Entity owner)
    {
        Entity e = Track(Qc.Spawn(className, origin, owner));
        if (model.Length != 0) Api.Entities.SetModel(e, model);
        return e;
    }

    // ---- thrown things -----------------------------------------------------------------------------------------------------

    private static void Amalgam(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        if (InAir(a) && LooksDown(a))
        {
            if (Qc.Hit(Api.Trace.Trace(a.Origin, a.Mins, a.Maxs, a.Origin - new Vector3(0f, 0f, 48f), MoveFilter.Normal, a))) return;
            Platform(c);
            c.Prepare(0.5f);
            return;
        }
        Vector3 org = c.ShotOrigin(c.View);
        Vector3 dir = QMath.Normalize(Qc.Aim(a, c.View, org, 1000f) + new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 0.04f);
        Launch(Shoot(c, org, dir * 1000f, "amalgam_goop") with
        {
            Model = "progs/proj_amalgoop.mdl", Move = MoveType.Toss, Damage = 24f, Life = 5f + 3f * Qc.Random(), Touch = GoopHit,
        });
        Qc.FireSound(a, "amalg/amalgshoot.wav");
        c.Prepare(MathF.Max(0.05f, Qc.Random() * 0.5f));
    }

    private static void GoopHit(Entity self, Entity other)
    {
        if (Qc.Damageable(other))
        {
            if (self.Owner is { } owner && Qc.ValidTarget(other, owner)) QuakeProjectileManager.HitDirect(self, other, self.Smb().Dmg);
            Qc.Remove(self);
            return;
        }
        // Sticks to the wall and hurts whoever walks into it.
        self.Velocity = Vector3.Zero;
        self.MoveType = MoveType.None;
        self.Solid = Solid.Trigger;
        Api.Entities.SetOrigin(self, self.Origin);
    }

    private static void Platform(WeaponContext c)
    {
        Entity a = c.Actor;
        Moves m = Of(c);
        if (m.Platform is { IsFreed: false } old) Qc.Remove(old);
        // The top of the platform is right under the feet.
        Entity e = Prop("amalgam_plat", "progs/star_amalgam_plat.mdl", a.Origin + new Vector3(0f, 0f, a.Mins.Z - 17f), a);
        m.Platform = e;
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, -24f), new Vector3(16f));
        // Without an owner, because nobody collides with a thing of their own.
        e.Owner = null;
        e.Solid = Solid.BBox;
        e.TakeDamage = DamageMode.Aim;
        e.MaxHealth = 75f;
        e.SetResourceExplicit(ResourceType.Health, 75f);
        e.Smb().CanDrag = true;
        e.GtEventDamage = static (self, _, _, _, damage, _, _) =>
        {
            float health = Qc.Health(self) - damage;
            self.SetResourceExplicit(ResourceType.Health, MathF.Max(0f, health));
            if (health > 0f) return;
            self.TakeDamage = DamageMode.No;
            Qc.RemoveAfter(self, 0f);
        };
        Api.Entities.SetOrigin(e, e.Origin);
        Qc.Sound(e, SoundChannel.Body, "break/rock_impact.wav");
        float until = Qc.Time + 5f;
        Qc.ThinkIn(e, 0.1f, Tick);

        void Tick(Entity self)
        {
            if (a.GroundEntity == self) until = MathF.Max(until, Qc.Time + 3f);
            if (Qc.Time >= until) { Qc.Remove(self); return; }
            Qc.ThinkIn(self, 0.1f, Tick);
        }
    }

    private static void Bender(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Vector3 org = c.ShotOrigin(c.View);
        Launch(Shoot(c, org, Qc.Aim(c.Actor, c.View, org, 1000f) * 1000f + new Vector3(0f, 0f, 50f), "bender_head") with
        {
            Model = "progs/h_bender.mdl", Move = MoveType.Toss, Life = 7f, Damage = 120f, Spin = new Vector3(300f, 0f, 0f),
            Touch = static (self, _) => QuakeProjectileManager.Explode(self, 120f),
        });
        Say(c.Actor, Qc.Random() < 0.5f ? "kirby/bender_scream.wav" : "kirby/bender_scream2.wav");
        c.Prepare(1f);
    }

    private static void Bomb(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Qc.FireSound(c.Actor, "weapons/sword_swing.wav");
        c.Prepare(0.7f);
        c.After(0.4f, () => Launch(Shoot(c, c.ShotOrigin(c.View), c.View.F * 500f + new Vector3(0f, 0f, 20f), "star_bomb") with
        {
            Look = QuakeProjectileId.StarBomb, Move = MoveType.Bounce, HalfSize = 14f, Life = 1f, Damage = 120f,
            Touch = static (self, other) =>
            {
                if (Qc.Damageable(other)) Boom(self);
                else Qc.HitSound(self, "weapons/bounce.wav");
            },
            Expire = Boom,
        }));

        static void Boom(Entity self) => QuakeProjectileManager.Explode(self, 120f, null, 144f);
    }

    /// <summary>Rubble rises all around and blows up. It takes Kirby's strength for a while.</summary>
    private static void Crash(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        Say(a, "kirby/crash_charge.wav");
        int count = 12 + Qc.RandomInt(21);
        for (int i = 0; i < count; i++)
        {
            Vector3 to = a.Origin + Qc.RandomVec() * 256f;
            TraceResult path = Qc.Trace(a.Origin, to, a, MoveFilter.WorldOnly);
            Entity rock = Prop("crash_rubble", $"maps/ad_brk/rock0{1 + Qc.RandomInt(4)}.bsp", path.EndPos, a);
            rock.Smb().DeathType = Cause;
            rock.MoveType = MoveType.Noclip;
            rock.Velocity = new Vector3(0f, 0f, 8f);
            rock.AVelocity = Qc.RandomVec() * 200f;
            Qc.ThinkIn(rock, 2f, static self => QuakeProjectileManager.Explode(self, 120f, self.Owner));
        }
        c.After(2f, () => Say(a, "kirby/crash_boom.wav"));
        c.Prepare(3f);
    }

    private static void Cheddar(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        for (int i = 0; i < 7; i++) c.After(0.1f * i, () => Say(a, "kirby/cheddar_eat.wav"));
        c.After(0.7f, () => Say(a, "kirby/cheddar_spit.wav"));
        for (int i = 0; i < 20; i++) c.After(0.7f + 0.1f * i, () => Launch(Shoot(c, c.ShotOrigin(c.View), c.View.F * 500f + new Vector3(0f, 0f, 20f), "acidspit") with
        {
            Model = "progs/s_macpool.mdl", Move = MoveType.Toss, Damage = 15f, Life = 5f, Touch = CheddarHit,
        }));
        c.Prepare(2.8f);
    }

    private static void CheddarHit(Entity self, Entity other)
    {
        if (self.Owner is { } owner)
        {
            if (Foe(other, owner))
            {
                QuakeProjectileManager.HitDirect(self, other, 15f);
                StatusEffectManager.Extend(other, QuakeStatusEffectId.Poisoned, 7f);
            }
            else if (!Qc.Damageable(other))
            {
                Entity pool = Prop("cheddar_pool", "progs/s_macpool.mdl", self.Origin, owner);
                Qc.RemoveAfter(pool, 1f);
            }
        }
        Qc.Remove(self);
    }

    private static void Dragon(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        Vector3 f = c.View.F;
        Entity e = Prop("star_dragon", "progs/star_chthon_dragon.mdl", a.Origin - f * 250f + new Vector3(0f, 0f, 84f), a);
        e.MoveType = MoveType.Noclip;
        e.Velocity = f * 650f;
        e.Angles = QMath.VecToAngles(f);
        Moves hits = new();
        float until = Qc.Time + 2f;
        Qc.Sound(e, SoundChannel.Body, "kirby/dragon_fly.wav");
        Say(a, "kirby/dragon_fire.wav");
        Qc.Sound(a, SoundChannel.Voice, Qc.Pick("player_kirby/ability_super{0}.wav", 2));
        Qc.ThinkIn(e, 0.05f, Tick);
        c.Prepare(2f);

        void Tick(Entity self)
        {
            if (Qc.Time >= until) { Qc.Remove(self); return; }
            foreach (Entity it in ChampionTools.Foes(a, self.Origin, 144f).ToArray())
            {
                if (!hits.May(it, 0.5f)) continue;
                Qc.Damage(it, self, a, Qc.IsPlayer(it) ? 40f : 100f, Cause);
                if (Qc.IsAlive(it)) StatusEffectManager.Extend(it, QuakeStatusEffectId.Burning, 3f + 2f * Qc.Random());
            }
            Qc.ThinkIn(self, 0.05f, Tick);
        }
    }

    // ---- the cook's cauldron -------------------------------------------------------------------------------------------------

    private static void Cook(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        Moves m = Of(c);
        if (m.Cauldron is not { IsFreed: false } pot)
        {
            Entity thrown = Prop("cauldron", "progs/cauldron.mdl", c.ShotOrigin(c.View), a);
            thrown.MoveType = MoveType.Toss;
            thrown.Solid = Solid.Trigger;
            Api.Entities.SetSize(thrown, new Vector3(-16f, -16f, 0f), new Vector3(16f, 16f, 32f));
            thrown.Velocity = c.View.F * 200f + new Vector3(0f, 0f, 20f);
            m.Cauldron = thrown;
            Qc.FireSound(a, "weapons/sword_swing.wav");
            CookPot(thrown, a);
        }
        else
        {
            Qc.FireSound(a, "enviro/pinhead/pindef.wav");
            SmbState s = pot.Smb();
            if (s.Speed == 1f)
            {
                // Everybody around comes to see what is for dinner.
                s.Cnt++;
                foreach (Entity it in Qc.InRadius(pot.Origin, 512f))
                    if (Qc.IsMonster(it) && Qc.IsAlive(it) && it.Enemy is not null && !ChampionTools.IsBoss(it) && it.Smb().Charmer is null)
                        it.Enemy = pot;
                s.Noise = "boiling";
            }
        }
        c.Prepare(1f);
    }

    /// <summary>Speed 1 = landed; Cnt = meals still to come out; Noise "boiling" = being cooked in.</summary>
    private static void CookPot(Entity pot, Entity owner)
    {
        SmbState s = pot.Smb();
        s.Wait = Qc.Time + 3f;
        s.DeathType = Cause;
        s.Speed = 0f;
        Qc.ThinkIn(pot, 0.05f, Tick);

        void Tick(Entity self)
        {
            if (Qc.Time >= s.Wait) { Qc.Remove(self); return; }
            Qc.ThinkIn(self, 0.05f, Tick);
            if (s.Speed == 0f)
            {
                if (!QuakeGame.OnGround(self)) return;
                self.MoveType = MoveType.None;
                s.Speed = 1f;
                s.CanDrag = true;
                s.Wait = Qc.Time + 10f;
                self.MaxHealth = 200f;
                self.SetResourceExplicit(ResourceType.Health, 200f);
                return;
            }
            if (s.Noise.Length == 0 || Qc.Time < s.Delay) return;
            s.Delay = Qc.Time + 0.5f;
            if (s.Cnt > 0f)
            {
                bool super = s.Cnt >= 10f;
                s.Cnt -= super ? 10f : 1f;
                Serve(Qc.Center(self) + new Vector3(0f, 0f, 12f), owner, super);
                Qc.HitSound(self, "enviro/pinhead/pinback.wav");
            }
            foreach (Entity it in ChampionTools.Foes(owner, self.Origin, 200f).ToArray()) Qc.Damage(it, self, owner, 40f, Cause);
        }
    }

    private static void Serve(Vector3 origin, Entity owner, bool super)
    {
        Entity food = Prop("star_food", "progs/goofygib_burger.mdl", origin, owner);
        food.MoveType = MoveType.Toss;
        food.Solid = Solid.Trigger;
        Api.Entities.SetSize(food, new Vector3(-12f), new Vector3(12f));
        food.Velocity = new Vector3(Qc.Crandom() * 150f, Qc.Crandom() * 150f, 250f);
        food.Touch = (self, other) =>
        {
            if (!Qc.IsPlayer(other) || !Qc.Heal(other, super ? 100f : 10f, super)) return;
            Qc.HitSound(other, "items/r_item1.wav");
            Qc.Remove(self);
        };
        Qc.RemoveAfter(food, 20f);
    }

    // ---- kangaroo and knights ------------------------------------------------------------------------------------------------

    private static void Kangaroo(WeaponContext c, bool fire)
    {
        Entity a = c.Actor;
        Moves m = Of(c);
        if (QuakeGame.OnGround(a)) m.AirUsed = false;
        if (Continue(c, m, 50f, bounce: false)) return;
        if (!Starts(c, fire)) return;
        if (InAir(a) && LooksDown(a)) { Slam(c, m, "kirby/cutter_slam.wav", Forward(a) * 500f); return; }
        if (LooksUp(a) && !m.AirUsed) { Uppercut(c, m, 800f, "kirby/cutter_slam.wav"); return; }
        Boomerang(c);
        c.Prepare(0.3f);
    }

    private static void Boomerang(WeaponContext c)
    {
        Entity a = c.Actor;
        Vector3 org = c.ShotOrigin(c.View);
        float back = Qc.Time + 0.7f;
        Qc.FireSound(a, "weapons/sword_swing.wav");
        Track(QuakeProjectileManager.Reaper(Shoot(c, org, Qc.Aim(a, c.View, org, 700f) * 700f, "star_boomerang") with
        {
            Model = "progs/boomerang.mdl", Move = MoveType.BounceMissile, Damage = 40f, Life = 8f, Spin = new Vector3(0f, 512f, 0f),
        }, 40f, 0.1f, step: self =>
        {
            if (Qc.Time < back) return;
            if (!Qc.IsAlive(a) || (Qc.Center(a) - self.Origin).Length() < 48f) { Qc.Remove(self); return; }
            self.MoveType = MoveType.Noclip;
            QuakeProjectileManager.Steer(self, a);
        }));
    }

    private static void Sword(WeaponContext c, bool fire)
    {
        Entity a = c.Actor;
        Moves m = Of(c);
        if (QuakeGame.OnGround(a)) m.AirUsed = false;
        if (Continue(c, m, 70f, bounce: true)) return;
        if (!fire && c.Ready) m.Slices = 0;
        if (!Starts(c, fire)) return;
        if (InAir(a) && LooksDown(a)) { Slam(c, m, "kirby/slam.wav", a.Velocity with { Z = 0f }); return; }
        if (LooksUp(a) && !m.AirUsed) { Uppercut(c, m, 600f, "kirby/slice_upper.wav"); return; }
        if (m.Slices >= 4 && QuakeGame.OnGround(a))
        {
            m.Slices = 0;
            Say(a, "kirby/slice_spam.wav");
            for (int i = 0; i < 5; i++) c.After(0.1f * i, () => Slice(c, 64f, 1));
            c.Prepare(0.8f);
            return;
        }
        m.Slices++;
        Say(a, "kirby/slice.wav");
        c.After(0.2f, () => Slice(c, 60f + 26f * Qc.Random(), 2));
        c.Prepare(0.4f);
    }

    private static void Slice(WeaponContext c, float range, int most)
    {
        Entity a = c.Actor;
        Vector3 eye = c.Eye, f = c.View.F;
        int hits = 0;
        foreach (Entity it in ChampionTools.Foes(a, eye, range + 48f, sight: true).OrderBy(it => (Qc.Center(it) - eye).LengthSquared()).ToArray())
        {
            if (hits >= most) break;
            Vector3 near = Vector3.Clamp(eye, it.AbsMin, it.AbsMax), to = Qc.Center(it) - eye;
            if ((near - eye).Length() > range || Vector3.Dot(QMath.Normalize(to), f) < 0.5f) continue;
            Qc.Blood(it, near, f * 100f, 40f);
            Qc.Damage(it, a, a, 40f, Cause);
            hits++;
        }
        if (hits != 0) Qc.HitSound(a, "kirby/slam_hit.wav");
    }

    private static void Slam(WeaponContext c, Moves m, string sound, Vector3 along)
    {
        m.Begin(Move.Slam, 5f);
        c.Actor.Velocity = along with { Z = -800f };
        Say(c.Actor, sound);
        c.Prepare(0.5f);
    }

    private static void Uppercut(WeaponContext c, Moves m, float up, string sound)
    {
        Entity a = c.Actor;
        m.AirUsed = true;
        m.Begin(Move.Uppercut, 0.8f);
        a.Velocity = a.Velocity with { Z = MathF.Max(up, a.Velocity.Z + up) };
        Qc.LeaveGround(a);
        Say(a, sound);
        c.Prepare(0.5f);
    }

    /// <summary>A slam or uppercut under way; false when there is none.</summary>
    private static bool Continue(WeaponContext c, Moves m, float damage, bool bounce)
    {
        if (m.Now == Move.None) return false;
        Entity a = c.Actor;
        if (Qc.Time >= m.Until || a.WaterLevel > 1 || !Qc.IsAlive(a)) { m.Now = Move.None; return false; }
        Vector3 f = Forward(a);
        if (m.Now == Move.Uppercut)
        {
            Vector3 center = a.Origin + f * 64f;
            foreach (Entity it in Within(a, center - new Vector3(32f), center + new Vector3(32f)))
            {
                if (!m.May(it, bounce ? 0.5f : 0.4f)) continue;
                ChampionTools.Push(it, f, 0f, 750f);
                Qc.Damage(it, a, a, damage, Cause);
                Qc.HitSound(a, "kirby/slam_hit.wav");
            }
            if (bounce ? a.Velocity.Z <= 0f : m.Until - Qc.Time <= 0.4f)
            {
                m.Now = Move.None;
                // The cutter comes down again by itself.
                if (!bounce) Slam(c, m, "kirby/cutter_slam.wav", f * 500f);
            }
            return true;
        }
        Vector3 feet = a.Origin + a.Mins;
        foreach (Entity it in Within(a, feet - new Vector3(8f, 8f, 40f), a.Origin + new Vector3(a.Maxs.X + 8f, a.Maxs.Y + 8f, 0f)))
        {
            if (!m.May(it, 0.4f)) continue;
            if (!bounce) ChampionTools.Push(it, f, 100f, -600f);
            Qc.Damage(it, a, a, damage, Cause);
            Qc.HitSound(a, "kirby/slam_hit.wav");
            if (!bounce) continue;
            a.Velocity = a.Velocity with { Z = 400f };
            m.AirUsed = false;
            m.Now = Move.None;
            c.AttackFinished = Qc.Time + 0.5f;
            return true;
        }
        if (QuakeGame.OnGround(a))
        {
            m.Now = Move.None;
            if (!bounce)
            {
                Qc.RadiusDamage(a, a, 80f, Cause, a);
                Qc.Shockwave(a, a, new Vector3(0f, 0f, a.Mins.Z), 40f, 160f, 0f, 200f, Cause, "kirby/cutter_impact.wav");
            }
            c.AttackFinished = Qc.Time + 0.5f;
        }
        else if (a.Velocity.Z > -800f) a.Velocity = a.Velocity with { Z = -800f };
        return true;
    }

    private static Entity[] Within(Entity a, Vector3 low, Vector3 high)
        => [.. ChampionTools.Foes(a, (low + high) * 0.5f, 160f).Where(it => it.AbsMin.X <= high.X && it.AbsMax.X >= low.X && it.AbsMin.Y <= high.Y
            && it.AbsMax.Y >= low.Y && it.AbsMin.Z <= high.Z && it.AbsMax.Z >= low.Z)];

    // ---- shambler and vore ---------------------------------------------------------------------------------------------------

    private static void Spark(WeaponContext c, bool fire)
    {
        Entity a = c.Actor;
        Moves m = Of(c);
        if (m.Now == Move.DownZap)
        {
            if (Qc.Time >= m.Until || !InAir(a)) { m.Now = Move.None; c.AttackFinished = Qc.Time + 0.5f; return; }
            a.Velocity = a.Velocity with { Z = 0f };
            if (Qc.Time < m.NextStep) return;
            m.NextStep = Qc.Time + 0.1f;
            Vector3 end = Qc.Trace(a.Origin, a.Origin - new Vector3(0f, 0f, 1024f), a, MoveFilter.WorldOnly).EndPos;
            Qc.Lightning(a.Origin, end);
            Qc.LightningDamage(a.Origin, end, a, a, 20f, Cause);
            return;
        }
        if (Qc.Time < m.FieldUntil)
        {
            if (Qc.Time < m.NextStep) return;
            m.NextStep = Qc.Time + 0.1f;
            foreach (Entity it in ChampionTools.Foes(a, a.Origin, 200f, sight: true).Take(3).ToArray())
            {
                Qc.Lightning(a.Origin, Qc.Center(it));
                Qc.Damage(it, a, a, 10f, Cause);
            }
            return;
        }
        if (fire && c.Ready)
        {
            a.Smb().Kirby.Flying = false;
            if (!m.WasFiring && InAir(a) && LooksDown(a))
            {
                m.Begin(Move.DownZap, 1.5f);
                Say(a, "kirby/spark_downzap.wav");
                return;
            }
            m.WasFiring = true;
            m.Charge += 0.5f * Qc.FrameTime;
            if (m.Charge < 1f) return;
            m.Charge = 0f;
            m.WasFiring = false;
            m.FieldUntil = Qc.Time + 6f;
            m.NextStep = 0f;
            c.AttackFinished = Qc.Time + 6.5f;
            Say(a, "kirby/spark_passive.wav");
            return;
        }
        if (!m.WasFiring) return;
        float damage = 150f * m.Charge;
        m.WasFiring = false;
        m.Charge = 0f;
        Vector3 org = c.ShotOrigin(c.View);
        Launch(Shoot(c, org, Qc.Aim(a, c.View, org, 1000f) * 1000f, "star_spark") with
        {
            Look = QuakeProjectileId.SparkUpzap, Damage = MathF.Max(1f, damage), Touch = ChampionTools.Hit,
        });
        Say(a, "kirby/spark_upzap.wav");
        c.Prepare(1f);
    }

    private static void Whip(WeaponContext c, bool fire)
    {
        if (!Starts(c, fire)) return;
        Entity a = c.Actor;
        Say(a, "kirby/beam_whip.wav");
        for (int i = 0; i < 6; i++)
        {
            float height = 18f * (5 - i);
            c.After(0.1f * i, () =>
            {
                Vector3 from = c.Eye, to = from + c.View.F * 140f + c.View.U * height;
                TraceResult trace = Qc.Trace(from, to, a);
                Qc.Lightning(from, trace.EndPos);
                if (trace.Ent is { } hit && Qc.Damageable(hit) && Qc.ValidTarget(hit, a)) Qc.Damage(hit, a, a, 30f, Cause);
            });
        }
        c.Prepare(1.2f);
    }

    // ---- whole transformations -----------------------------------------------------------------------------------------------

    private static void Become(WeaponContext c, bool fire, QuakeChampionId form, float health)
    {
        if (!Starts(c, fire)) return;
        KirbyState k = c.Actor.Smb().Kirby;
        k.Ability = "";
        c.Prepare(0.5f);
        if (c.Actor is Player player && _module is { } module) module.Of(player).Transform(form, 20f, health);
    }
}
