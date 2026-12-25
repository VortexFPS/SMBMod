using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using DeathTypes = VortexArena.Common.Gameplay.Damage.DeathTypes;

namespace SMBMod.Server.Weapons;

/// <summary>angelicstaff.qc: heals its owner and up to three friends in front, and lifts one curse from each.</summary>
public sealed class AngelicStaff : QuakeWeaponBase
{
    public const float Healing = 20f;

    public AngelicStaff() : base(QuakeWeaponId.Angelicstaff)
    {
        Refire = 1f;
        ManaCost = 30f;
        Reach = 1000f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire || !c.Ready || !HasMana(c, ManaCost)) return;
        c.Prepare(Refire);
        Qc.FireSound(c.Actor, "weapons/angelicstaff_charge.wav");
        c.After(0.5f, () => Cast(c));
    }

    private void Cast(WeaponContext c)
    {
        Entity actor = c.Actor;
        if (!HasMana(c, ManaCost)) return;
        Qc.FireSound(actor, "weapons/angelicstaff_fire.wav");
        Qc.TakeMana(actor, ManaCost);
        float amount = Qc.MageArmor(actor) ? Healing * 1.5f : Healing;
        if (Qc.HasEffect(actor, QuakeStatusEffectId.Quad)) amount *= 2f;
        Bless(actor, amount);
        Vector3 forward = c.View.F;
        int healed = 0;
        foreach (Entity it in Qc.InRadius(actor.Origin, Reach))
        {
            if (healed >= 3) break;
            if (it == actor || !Qc.IsAlive(it) || Qc.IsUndead(it)) continue;
            bool friend = Qc.IsPlayer(it) ? SmbRules.Deathmatch == 0
                : Qc.IsMonster(it) && it.Smb().Charmer == actor && Qc.Health(it) + amount < it.MaxHealth;
            if (!friend || Vector3.Dot(QMath.Normalize(Qc.Center(it) - actor.Origin), forward) <= 0.66f) continue;
            if (Qc.Hit(Qc.Trace(c.Eye, Qc.Center(it), actor, MoveFilter.WorldOnly))) continue;
            Bless(it, amount);
            healed++;
        }
    }

    private static void Bless(Entity it, float amount)
    {
        Qc.Heal(it, amount, true);
        it.Smb().HealthRotCheck = Qc.Time + 5f;
        StatusEffectManager.Cleanse(it);
        Qc.Effect(QuakeEffectId.RuneHeal, it.Origin);
    }
}

/// <summary>bishop.qc: a fan of six bolts; the other button drops a chess king whose fall shakes everyone away.</summary>
public sealed class Bishop : QuakeWeaponBase
{
    public const int Bolts = 6;
    public const float KingMana = 50f;

    public Bishop() : base(QuakeWeaponId.Bishop)
    {
        Damage = 9f;
        Splash = 110f;
        Refire = 0.7f;
        ManaCost = 10f;
        Speed = 500f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!c.Ready) return;
        if (fire && HasMana(c, ManaCost))
        {
            c.Prepare(Refire);
            c.After(0.1f, () => Volley(c));
        }
        else if (alt && HasMana(c, KingMana))
        {
            c.Prepare(1.5f);
            Qc.TakeMana(c.Actor, KingMana);
            King(c);
        }
    }

    private void Volley(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.TakeMana(actor, ManaCost);
        Qc.FireSound(actor, Qc.Pick("weapons/bishop_fire{0}.wav", 2));
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v), dir = Qc.Aim(actor, v, org, Speed);
        for (int i = 0; i < Bolts; i++)
        {
            Vector3 way = dir + v.R * ((i - (Bolts - 1) * 0.5f) * 0.025f);
            QuakeProjectileManager.Launch(new Shot(actor, Id, org, way * Speed)
            {
                Look = QuakeProjectileId.BishopBolt, Damage = Damage, Life = 8f,
                Touch = static (p, other) =>
                {
                    if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                    Qc.SoundAt(p.Origin, Qc.Pick("weapons/bishop_impact{0}.wav", 3));
                    Qc.Effect(QuakeEffectId.BishopBoltExplode, p.Origin);
                    Qc.Remove(p);
                },
            });
        }
    }

    private void King(WeaponContext c)
    {
        Entity actor = c.Actor;
        Axes v = Axes.From(new Vector3(0f, Qc.ViewAngles(actor).Y, 0f));
        Vector3 at = Qc.Trace(actor.Origin, actor.Origin + v.F * 64f, actor, MoveFilter.WorldOnly).EndPos;
        Entity king = Qc.Spawn("bishop_king", at, actor);
        king.Angles = new Vector3(0f, Qc.ViewAngles(actor).Y, 0f);
        king.Smb().ClipGroup = actor.Smb().ClipGroup;
        Api.Entities.SetModel(king, "progs/king.mdl");
        Qc.ThinkIn(king, 0.4f, self =>
        {
            Qc.Shockwave(self, actor, Vector3.Zero, Splash, 210f, 240f, 75f, DeathType, Qc.Pick("weapons/bishop_blast{0}.wav", 2));
            Fade(self, 0.5f);
        });
    }

    internal static void Fade(Entity e, float seconds)
    {
        float start = Qc.Time;
        void Tick(Entity self)
        {
            self.Alpha = 1f - (Qc.Time - start) / seconds;
            if (self.Alpha <= 0.02f) Qc.Remove(self);
            else Qc.ThinkIn(self, 0.05f, Tick);
        }
        Tick(e);
    }
}

/// <summary>blizzard.qc: ice shards rain on the spot the player looks at.</summary>
public sealed class Blizzard : QuakeWeaponBase
{
    public Blizzard() : base(QuakeWeaponId.Blizzard)
    {
        Damage = 16f;
        Refire = 0.2f;
        ManaCost = 2f;
        Speed = 1200f;
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 aim = Qc.Trace(c.Eye, c.Eye + v.F * 800f, c.Actor).EndPos;
        for (int i = 0; i < 2; i++)
        {
            Vector3 start = aim + new Vector3(Qc.Crandom() * 350f, Qc.Crandom() * 350f, 1000f);
            Vector3 end = aim + new Vector3(Qc.Crandom() * 32f, Qc.Crandom() * 32f, 0f);
            QuakeProjectileManager.Reaper(new Shot(c.Actor, Id, start, QMath.Normalize(end - start) * Speed)
            {
                ClassName = "blizzard_shard", Look = QuakeProjectileId.BlizzardShard, Move = MoveType.Noclip, Damage = Damage, Life = 1000f / Speed,
                DeathType = DeathTypes.WithHitType(DeathType, QuakeDamageRules.Magic), Expire = Shatter,
            }, 16f, 0.2f, -1f, 1);
        }
    }

    private static void Shatter(Entity p)
    {
        Qc.SoundAt(p.Origin, "ice_queen/frostshard_impact.wav");
        Qc.Remove(p);
    }
}

/// <summary>invoker.qc: a long incantation, then 666 damage to every monster in a widening beam.</summary>
public sealed class Invoker : QuakeWeaponBase
{
    public Invoker() : base(QuakeWeaponId.Invoker)
    {
        Damage = 666f;
        Refire = 3f;
        ManaCost = 100f;
        Reach = 8192f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire || !c.Ready || c.Busy || !HasMana(c, ManaCost)) return;
        Entity actor = c.Actor;
        c.Prepare(Refire);
        Qc.FireSound(actor, "invoker/magic21.wav");
        Qc.Sound(actor, SoundChannel.WeaponAuto, "invoker/magic26.wav");
        c.After(0.75f, () => Qc.FireSound(actor, "invoker/magic07.wav"));
        c.After(1.65f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "invoker/energy_charge.wav"));
        c.After(1.675f, () => Blast(c));
    }

    private void Blast(WeaponContext c)
    {
        Entity actor = c.Actor;
        if (!HasMana(c, ManaCost)) return;
        Qc.TakeMana(actor, ManaCost);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v), dir = Qc.Aim(actor, v, org, Reach);
        Qc.Effect(QuakeEffectId.InvokerMuzzleflash, org, dir * 1000f);
        string type = DeathTypes.WithHitType(DeathType, QuakeDamageRules.Magic);
        foreach (Entity it in Qc.InRadius(actor.Origin, Reach))
        {
            if (it == actor || !Qc.Damageable(it) || !Qc.ValidTarget(it, actor) || it.Smb().IsProjectile) continue;
            Vector3 center = Qc.Center(it);
            float along = Vector3.Dot(center - org, dir);
            if (along < 0f) continue;
            float width = 70f + 50f * MathF.Min(1f, along / Reach) + (it.Maxs.X - it.Mins.X) * 0.5f;
            if ((center - (org + dir * along)).Length() > width) continue;
            TraceResult t = Qc.Trace(org, center, actor, MoveFilter.WorldOnly);
            if (Qc.Hit(t) && t.Ent != it) continue;
            Qc.HitSound(it, Qc.Pick("invoker/energy_hit{0}.wav", 4));
            Qc.Damage(it, actor, actor, Qc.IsMonster(it) ? Damage : Damage * 0.5f, type);
            if (!Qc.IsAlive(it) && (it.Smb().Traits & (TargetTraits.Boss | TargetTraits.Stationary)) == 0 && it.Solid != Solid.Bsp)
                it.Velocity = new Vector3(0f, 0f, 175f);
        }
    }
}

/// <summary>magic.qc: a spell book of three: fireball, storm cloud, protective bubble. The other button turns the page.</summary>
public sealed class Magic : QuakeWeaponBase
{
    public const int Fireball = 0, StormCloud = 1, Bubble = 2;
    public const string BubbleClass = "magic_bubble";
    private static readonly float[] Waits = [0.5f, 1f, 1.25f];

    public Magic() : base(QuakeWeaponId.Magic)
    {
        Damage = 25f;
        Splash = 30f;
        Speed = 1000f;
    }

    private string MagicDeath => DeathTypes.WithHitType(DeathType, QuakeDamageRules.Magic);

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        SmbState s = c.Actor.Smb();
        if (alt && Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.5f;
            s.MagicType = (s.MagicType + 1) % 3;
            c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.25f);
            Qc.Sound(c.Actor, SoundChannel.WeaponAuto, Qc.Random() < 0.05f ? "weapons/boobies.wav" : "weapons/magic_switch.wav");
        }
        if (!fire || !c.Ready) return;
        c.Prepare(Waits[s.MagicType]);
        switch (s.MagicType)
        {
            case Fireball: ShootFireball(c); break;
            case StormCloud: ShootCloud(c); break;
            default: BlowBubble(c); break;
        }
    }

    private void ShootFireball(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - v.U * 12f - v.R * 6f;
        Qc.FireSound(c.Actor, Qc.Pick("weapons/magic_fire_shoot{0}.wav", 3));
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            Look = QuakeProjectileId.MagicFireball, Damage = Damage, DeathType = MagicDeath,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other))
                {
                    StatusEffectManager.Extend(other, QuakeStatusEffectId.Burning, 4f);
                    QuakeProjectileManager.HitDirect(p, other, Damage * (1f + Qc.Random() * 0.2f));
                }
                Qc.RadiusDamage(p, p.Owner, Splash, p.Smb().DeathType, other);
                Qc.SoundAt(p.Origin, "weapons/magic_fire_explode.wav");
                Qc.Effect(QuakeEffectId.TeFuel, p.Origin);
                Qc.Remove(p);
            },
        });
    }

    private void ShootCloud(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Qc.FireSound(c.Actor, Qc.Pick("weapons/magic_stormcloud_shoot{0}.wav", 2));
        Entity cloud = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, 50f) * 50f)
        {
            ClassName = "magic_stormcloud", Model = "progs/stormcloud.mdl", Solid = Solid.Trigger, Damage = 8f, DeathType = MagicDeath,
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) return;
                Qc.Effect(QuakeEffectId.SmokeRing, p.Origin);
                Qc.Remove(p);
            },
        });
        cloud.Smb().Wait = Qc.Time + 10f;
        QuakeProjectileManager.Every(cloud, 0.1f, static p =>
        {
            Qc.Effect(QuakeEffectId.Stormcloud, p.Origin);
            if (Qc.InLiquid(p.Origin))
            {
                Qc.RadiusDamage(p, p.Owner, 50f, p.Smb().DeathType);
                Qc.Remove(p);
                return;
            }
            foreach (Entity it in Qc.InRadius(p.Origin, 100f))
            {
                if (it == p || it == p.Owner || !Qc.Damageable(it) || !Qc.ValidTarget(it, p.Owner) || it.Smb().IsProjectile) continue;
                if (Qc.Center(it).Z > p.Origin.Z || Qc.Hit(Qc.Trace(p.Origin, Qc.Center(it), p, MoveFilter.WorldOnly))) continue;
                Qc.Lightning(p.Origin, Qc.Center(it));
                Qc.HitSound(p, "weapons/magic_stormcloud_hit.wav", 0.5f);
                QuakeProjectileManager.HitDirect(p, it, p.Smb().Dmg);
            }
        });
    }

    private void BlowBubble(WeaponContext c)
    {
        Entity actor = c.Actor;
        SmbState s = actor.Smb();
        if (s.Bubble is { IsFreed: false } old && old.ClassName == BubbleClass) Qc.Remove(old);
        Qc.FireSound(actor, "weapons/magic_bubble_shoot.wav");
        Entity bubble = Qc.Spawn(BubbleClass, actor.Origin, actor);
        Api.Entities.SetModel(bubble, "progs/magic_bubble.mdl");
        bubble.Alpha = 0.5f;
        bubble.Smb().Cnt = 10f;
        bubble.Smb().Wait = Qc.Time + 20f;
        s.Bubble = bubble;
        Protect(bubble);
    }

    private static void Protect(Entity bubble)
    {
        SmbState b = bubble.Smb();
        if (bubble.Owner is not { } owner || !Qc.IsAlive(owner) || owner.Smb().Bubble != bubble || Qc.Time >= b.Wait || b.Cnt <= 0f)
        {
            Qc.SoundAt(bubble.Origin, Qc.Pick("weapons/magic_bubble_pop{0}.wav", 3));
            if (bubble.Owner?.Smb() is { } s && s.Bubble == bubble) s.Bubble = null;
            Qc.Remove(bubble);
            return;
        }
        Api.Entities.SetOrigin(bubble, owner.Origin);
        foreach (Entity it in QuakeProjectileManager.Live.ToArray())
        {
            if (b.Cnt <= 0f) break;
            if ((it.Origin - owner.Origin).Length() > 100f || it.Owner is not { } enemy || enemy == owner || it.Velocity == Vector3.Zero) continue;
            if (!Qc.ValidTarget(owner, enemy)) continue;
            float speed = it.Velocity.Length();
            it.Owner = owner;
            it.Enemy = enemy;
            it.Smb().ClipGroup = owner.Smb().ClipGroup;
            it.Velocity = QMath.Normalize(enemy.Origin + Qc.RandomVec() * 200f + new Vector3(0f, 0f, 250f) - it.Origin) * speed;
            it.Angles = QMath.VecToAngles(it.Velocity);
            b.Cnt--;
            Qc.HitSound(bubble, "weapons/magic_bubble_deflect.wav");
        }
        Qc.ThinkIn(bubble, 0.1f, Protect);
    }
}

/// <summary>staff.qc: vines, a thunder storm or a sunbeam. The other button chooses.</summary>
public sealed class Staff : QuakeWeaponBase
{
    public const int Vines = 0, Thunder = 1, Sunbeam = 2;
    public const float VineMana = 12f, ThunderMana = 100f, BeamManaPerSecond = 20f, BeamRange = 1024f;

    public Staff() : base(QuakeWeaponId.Staff)
    {
        Damage = 12f;
        Splash = 70f;
        Refire = 0.7f;
        ManaCost = VineMana;
    }

    private string MagicDeath => DeathTypes.WithHitType(DeathType, QuakeDamageRules.Magic);

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        Entity actor = c.Actor;
        SmbState s = actor.Smb();
        if (c.Flag)
        {
            // The sunbeam burns for as long as the button is held.
            if (!fire || alt || s.StaffType != Sunbeam || !HasMana(c, 3f))
            {
                c.Flag = false;
                c.AttackFinished = Qc.Time + 0.25f;
                Api.Sound.Stop(actor, SoundChannel.WeaponSingle);
            }
            else Beam(c);
        }
        if (alt && Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.5f;
            s.StaffType = (s.StaffType + 1) % 3;
            c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.25f);
            Qc.Sound(actor, SoundChannel.WeaponAuto, $"weapons/staff_spell{s.StaffType}.wav");
        }
        if (!fire || c.Flag || !c.Ready) return;
        switch (s.StaffType)
        {
            case Vines when HasMana(c, VineMana):
                Qc.TakeMana(actor, VineMana);
                Qc.FireSound(actor, "weapons/staff_vine_fire.wav");
                c.Prepare(Refire);
                c.After(0.2f, () => Grow(c));
                break;
            case Thunder when HasMana(c, ThunderMana):
                Qc.FireSound(actor, "ambience/wind2.wav");
                c.Prepare(2f);
                Entity rune = Qc.Spawn("staff_thunder", Qc.Center(actor), actor);
                Api.Entities.SetModel(rune, "progs/staff_thunder.mdl");
                Qc.RemoveAfter(rune, 1.2f);
                c.After(0.9f, () => Strike(c));
                break;
            case Sunbeam when HasMana(c, 5f):
                Qc.Sound(actor, SoundChannel.WeaponSingle, "weapons/lgbeam_fire.wav", 1f, 1f, true);
                c.Prepare(0.5f);
                c.Flag = true;
                Qc.Effect(QuakeEffectId.SunbeamMuzzleflash, c.ShotOrigin(c.View));
                Beam(c);
                break;
        }
    }

    protected internal override void Lowered(WeaponContext c)
    {
        if (c.Flag) Api.Sound.Stop(c.Actor, SoundChannel.WeaponSingle);
    }

    private void Grow(WeaponContext c)
    {
        Entity actor = c.Actor;
        Vector3 org = c.ShotOrigin(c.View), forward = c.View.F;
        Vector3 mins = new(-16f, -16f, 0f), maxs = new(16f);
        for (int i = 1; i <= 3; i++)
        {
            if (!Deployed.Toss(org, forward * (400f * i), mins, maxs, actor, out Vector3 at))
            {
                if (i > 1) break;
                at = Deployed.Floor(actor.Origin);
            }
            Entity vines = Qc.Spawn("staff_vines", at, actor);
            Api.Entities.SetModel(vines, "progs/staff_vines.mdl");
            Qc.ThinkIn(vines, 0.7f, static self => Bishop.Fade(self, 0.5f));
            List<Entity> caught = [];
            Api.Entities.FindInBox(at + mins, at + maxs, caught);
            foreach (Entity it in caught)
                if (it != actor && Qc.Damageable(it) && !it.Smb().IsProjectile)
                    Qc.Damage(it, vines, actor, Damage + 5f * Qc.Random() + 5f * Qc.Random(), MagicDeath);
        }
    }

    private void Strike(WeaponContext c)
    {
        Entity actor = c.Actor;
        if (!HasMana(c, ThunderMana)) return;
        Vector3 top = Qc.Trace(actor.Origin, actor.Origin + new Vector3(0f, 0f, 256f), actor, MoveFilter.WorldOnly).EndPos;
        Vector3 bottom = Qc.Trace(actor.Origin, actor.Origin - new Vector3(0f, 0f, 256f), actor, MoveFilter.WorldOnly).EndPos;
        Vector3 pad = new(256f, 256f, 64f);
        List<Entity> under = [];
        Api.Entities.FindInBox(bottom - pad, top + pad, under);
        bool any = false;
        foreach (Entity it in under)
        {
            if (it == actor || !Qc.Damageable(it) || !Qc.ValidTarget(it, actor) || it.Smb().IsProjectile) continue;
            Qc.Lightning(Qc.Center(it) + new Vector3(0f, 0f, 256f), Qc.Center(it));
            Qc.Damage(it, actor, actor, Splash + 15f * Qc.Random(), MagicDeath);
            any = true;
        }
        if (!any) return; // nobody there: the storm costs nothing
        Qc.FireSound(actor, "ambience/thunder2.wav");
        Qc.TakeMana(actor, ThunderMana);
    }

    private void Beam(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.TakeMana(actor, BeamManaPerSecond * Qc.FrameTime);
        c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.25f);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        TraceResult t = Qc.Trace(org, org + Qc.Aim(actor, v, org, BeamRange) * BeamRange, actor);
        if (Qc.Time >= c.Time1)
        {
            c.Time1 = Qc.Time + 0.05f;
            Qc.Lightning(org, t.EndPos);
        }
        if (t.Ent is not { } target || !Qc.Damageable(target)) return;
        float damage = (85f + 15f * Qc.Random()) * Qc.FrameTime;
        Qc.Damage(target, actor, actor, Qc.IsPlayer(target) ? damage * 0.5f : damage, MagicDeath);
    }
}

/// <summary>tome.qc: a demon scythe that gathers speed and bursts after its fifth victim.</summary>
public sealed class Tome : QuakeWeaponBase
{
    public Tome() : base(QuakeWeaponId.Tome)
    {
        Damage = 60f;
        Splash = 120f;
        ManaCost = 8f;
        Speed = 2000f;
        FireSound = "brain/teleport.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v), dir = Qc.Aim(c.Actor, v, org, Speed);
        QuakeProjectileManager.Reaper(new Shot(c.Actor, Id, org, dir * 50f)
        {
            ClassName = "demon_scythe", Look = QuakeProjectileId.DemonSickle, Damage = Damage, Life = 8f, Expire = Burst,
            Touch = static (p, other) => { if (!Qc.Damageable(other)) Burst(p); },
        }, 32f, 0.5f, Splash, 5, null, p =>
        {
            float speed = Vector3.Dot(p.Velocity, dir);
            if (speed < Speed) p.Velocity += dir * MathF.Min(Speed - speed, 0.1f * Qc.FrameTime * Speed);
        });
    }

    private static void Burst(Entity p)
    {
        Qc.SoundAt(p.Origin, "weapons/starfury_star_impact.wav");
        Qc.Effect(QuakeEffectId.TrDemonsickle, p.Origin);
        Qc.Remove(p);
    }
}

/// <summary>wand.qc: a slow vore ball that hunts.</summary>
public sealed class Wand : QuakeWeaponBase
{
    public Wand() : base(QuakeWeaponId.Wand)
    {
        Damage = 80f;
        Splash = 110f;
        Refire = 0.75f;
        ManaCost = 10f;
        Speed = 400f;
    }

    protected override void Fire(WeaponContext c)
    {
        c.After(0.1f, () => Qc.FireSound(c.Actor, "shalrath/attack2.wav"));
        c.After(0.3f, () => Shoot(c));
    }

    private void Shoot(WeaponContext c)
    {
        Axes v = c.View;
        Entity ball = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.Eye, Qc.Aim(c.Actor, v, c.Eye, Speed) * Speed)
        {
            ClassName = "vore_ball", Look = QuakeProjectileId.VoreSpike, Damage = Damage, Life = 10f, Spin = new Vector3(300f),
            Touch = (p, other) =>
            {
                if (Qc.IsUndead(other)) QuakeProjectileManager.HitDirect(p, other, Splash);
                QuakeProjectileManager.Explode(p, Damage);
            },
        });
        Vortexbeater.Seek(ball, 250f, 0.33f, 500f, static e => e.Origin + new Vector3(0f, 0f, 10f));
    }
}

/// <summary>mushroom.qc: plant it. It heals players and draws monsters away from them.</summary>
public sealed class Mushroom : QuakeWeaponBase
{
    public const string PlantedClass = "mushroom";

    public Mushroom() : base(QuakeWeaponId.Mushroom)
    {
        Refire = 0.7f;
        ManaCost = 50f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Fire(WeaponContext c)
        => Deployed.Drop(c.Actor, Id, PlantedClass, "progs/mushroom.mdl", 400f, 64f, static e =>
        {
            e.Solid = Solid.BBox;
            e.TakeDamage = DamageMode.Aim;
            e.MaxHealth = 80f;
            e.SetResourceExplicit(ResourceType.Health, 80f);
            e.GtEventDamage = static (self, _, _, _, damage, _, _) =>
            {
                float health = Qc.Health(self) - damage;
                self.SetResourceExplicit(ResourceType.Health, MathF.Max(0f, health));
                if (health <= 0f) { self.TakeDamage = DamageMode.No; Qc.RemoveAfter(self, 0f); }
            };
            e.Smb().Wait = Qc.Time + 10f;
            Qc.ThinkIn(e, 1f, Glow);
        });

    private static void Glow(Entity self)
    {
        if (Qc.Time >= self.Smb().Wait) { Qc.Remove(self); return; }
        Qc.Effect(QuakeEffectId.QccMushroom, self.Origin);
        foreach (Entity it in Qc.InRadius(self.Origin, 512f))
        {
            if (Deployed.Friend(it, self.Owner))
            {
                if ((it.Origin - self.Origin).Length() > 150f || Qc.Health(it) >= 150f || !Qc.Heal(it, 5f, true)) continue;
                it.Smb().HealthRotCheck = MathF.Max(it.Smb().HealthRotCheck, Qc.Time + 2f);
                Qc.HitSound(it, "items/r_item1.wav");
            }
            else if (Qc.IsMonster(it) && Qc.IsAlive(it) && it.Enemy is not null && (it.Smb().Traits & TargetTraits.Boss) == 0 && Qc.Random() < 0.25f)
                it.Enemy = self;
        }
        Qc.ThinkIn(self, 1f, Glow);
    }
}

/// <summary>mayo.qc: a jar that breaks on monsters and leaves a poisonous pool on the ground.</summary>
public sealed class Mayo : QuakeWeaponBase
{
    public Mayo() : base(QuakeWeaponId.Mayo)
    {
        Damage = 50f;
        Splash = 50f;
        Refire = 0.7f;
        ManaCost = 8f;
        Speed = 600f;
    }

    protected override void Fire(WeaponContext c) => c.After(0.3f, () =>
    {
        Entity actor = c.Actor;
        Qc.FireSound(actor, "hknight/slash1.wav");
        Qc.Punch(actor, -2f);
        Axes v = c.View;
        QuakeProjectileManager.Launch(new Shot(actor, Id, c.ShotOrigin(v) + v.R * 12f, GrenadeLauncher.Toss(c, Speed))
        {
            ClassName = "grenade", Look = QuakeProjectileId.Mayo, Move = MoveType.Toss, Damage = Damage, Life = 2.5f, Spin = new Vector3(300f),
            Expire = Smash,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, Damage);
                else Pool(p);
                Smash(p);
            },
        });
    });

    private static void Smash(Entity p)
    {
        Qc.RadiusDamage(p, p.Owner, 50f, p.Smb().DeathType, p.Owner);
        Qc.SoundAt(p.Origin, "weapons/jarsmash.wav");
        Qc.Effect(QuakeEffectId.MayoSmash, p.Origin);
        Qc.Remove(p);
    }

    private static void Pool(Entity jar)
    {
        Vector3 mins = new(-20f, -20f, 0f), maxs = new(20f, 20f, 4f);
        Entity pool = Qc.Spawn("mayo_pool", Deployed.Floor(jar.Origin), jar.Owner);
        Api.Entities.SetModel(pool, "progs/s_mayo.mdl");
        Api.Entities.SetSize(pool, mins, maxs);
        pool.Smb().ClipGroup = jar.Smb().ClipGroup;
        float until = Qc.Time + 4.1f;
        void Tick(Entity self)
        {
            if (Qc.Time >= until) { Bishop.Fade(self, 1f); return; }
            List<Entity> inside = [];
            Api.Entities.FindInBox(self.Origin + mins, self.Origin + maxs, inside);
            foreach (Entity it in inside)
                if (it != self.Owner && (Qc.IsPlayer(it) || Qc.IsMonster(it)) && Qc.IsAlive(it) && Qc.ValidTarget(it, self.Owner))
                    StatusEffectManager.Extend(it, QuakeStatusEffectId.Poisoned, 7f);
            Qc.ThinkIn(self, 0.05f, Tick);
        }
        Tick(pool);
    }
}
