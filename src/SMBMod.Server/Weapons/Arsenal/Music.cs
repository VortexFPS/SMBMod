using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>An instrument: costs mana, plays at a random pitch and lets off a ring of smoke at most four times a second.</summary>
public abstract class Instrument : QuakeWeaponBase
{
    protected Instrument(QuakeWeaponId id) : base(id) => RandomPitch = true;

    protected static void Smoke(WeaponContext c, Vector3 at, Vector3 drift)
    {
        if (Qc.Time <= c.Time1) return;
        c.Time1 = Qc.Time + 0.25f;
        Qc.Effect(QuakeEffectId.SmokeRing, at, drift);
    }

    /// <summary>The point in front of the player's mouth or hands, never behind a wall.</summary>
    protected static Vector3 Bell(WeaponContext c, in Axes v, float forward = 14f, float up = -8f)
        => Qc.Trace(c.Actor.Origin, c.Eye + v.U * up + v.F * forward, c.Actor).EndPos;

    protected static Vector3 Scatter(in Axes v, Vector3 dir, float spread)
        => dir + v.R * (Qc.Crandom() * spread) + v.U * (Qc.Crandom() * spread);
}

/// <summary>bagpipes.qc: three volleys of weaving notes that find their own way when someone is near.</summary>
public sealed class Bagpipes : Instrument
{
    public Bagpipes() : base(QuakeWeaponId.Bagpipes)
    {
        Damage = 20f;
        Refire = 1f;
        ManaCost = 8f;
        Speed = 700f;
        FireSound = "weapons/bagpipes_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Play(c, 0);
        c.After(0.2f, () => Play(c, 1));
        c.After(0.4f, () => Play(c, 2));
    }

    private void Play(WeaponContext c, int n)
    {
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed) + v.R * (n * -4f * 0.005f);
        Vector3 right = v.R;
        Entity note = QuakeProjectileManager.Note(c.Actor, Id, org + Qc.RandomVec() * 10f, dir * Speed, Damage, resistedAs: QuakeAmmo.Nails);
        float born = Qc.Time, seek = Qc.Time + 0.1f;
        QuakeProjectileManager.Every(note, 0.001f, p =>
        {
            if (p.Enemy is not null) return;
            p.Velocity = (dir + right * (0.15f * MathF.Sin(8f * (Qc.Time - born)))) * Speed;
            if (Qc.Time < seek) return;
            seek = Qc.Time + 0.2f;
            p.Enemy = Qc.NearbyTarget(p, p.Owner, 200f, null, true);
            if (p.Enemy is { } prey) QuakeProjectileManager.Steer(p, prey);
        }, QuakeProjectileManager.CartoonBurst, 0.001f);
    }
}

/// <summary>banjo.qc: six notes side by side.</summary>
public sealed class Banjo : Instrument
{
    public const int Notes = 6;

    public Banjo() : base(QuakeWeaponId.Banjo)
    {
        Damage = 10f;
        Refire = 0.4f;
        ManaCost = 5f;
        Speed = 600f;
        Kick = -2f;
        FireSound = "weapons/banjo_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed);
        for (int i = 0; i < Notes; i++)
            QuakeProjectileManager.Note(c.Actor, Id, org, (dir + v.R * ((i - (Notes - 1) * 0.5f) * 0.05f)) * Speed, Damage);
    }
}

/// <summary>bongos.qc: a blast around the player that leaves them alone.</summary>
public sealed class Bongos : Instrument
{
    public Bongos() : base(QuakeWeaponId.Bongos)
    {
        Damage = 100f;
        Refire = 0.25f;
        ManaCost = 5f;
        FireSound = "weapons/bongos_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Smoke(c, Bell(c, v), v.U * 100f);
        Qc.RadiusDamage(c.Actor, c.Actor, Damage, DeathType, c.Actor);
    }
}

/// <summary>doot.qc: a handful of lobbed notes, and now and then one very large brown one.</summary>
public sealed class Doot : Instrument
{
    public Doot() : base(QuakeWeaponId.Doot)
    {
        Damage = 15f;
        Refire = 0.4f;
        ManaCost = 5f;
        Speed = 450f;
        FireSound = "weapons/fastdoot.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = Bell(c, v), dir = Qc.Aim(c.Actor, v, org, Speed);
        bool brown = Qc.Random() < 0.1f;
        int count = brown ? 1 : 1 + Qc.RandomInt(8);
        if (brown) Qc.Effect(QuakeEffectId.BrownNote, org, dir * 50f);
        for (int i = 0; i < count; i++)
        {
            Entity note = QuakeProjectileManager.Note(c.Actor, Id, org, Scatter(v, dir, brown ? 0f : 0.15f) * Speed + v.U * 100f,
                brown ? Damage * 2f : Damage, 2.5f, move: MoveType.Toss);
            if (brown) note.Smb().Scale = 4f;
        }
        Ring(c, org, dir);
    }

    /// <summary>The ring of smoke lifts the player when they fly into it: fire at the floor and jump.</summary>
    private static void Ring(WeaponContext c, Vector3 org, Vector3 dir)
    {
        Entity ring = Qc.Spawn("doot_ring", org, c.Actor);
        ring.MoveType = MoveType.FlyMissile;
        ring.Velocity = dir * 400f;
        float until = Qc.Time + 0.3f;
        bool done = false;
        void Tick(Entity self)
        {
            if (Qc.Time >= until || self.Owner is not { } owner || !Qc.IsAlive(owner)) { Qc.Remove(self); return; }
            bool wall = Qc.Hit(Qc.Trace(self.Origin, self.Origin + self.Velocity * 0.05f, owner, MoveFilter.WorldOnly));
            if (wall && !done && (owner.Origin - self.Origin).Length() < 50f)
            {
                done = true;
                owner.Velocity.Z = 400f * 100f / MathF.Max(1f, (owner.Maxs - owner.Mins).Length());
                Qc.LeaveGround(owner);
            }
            Qc.ThinkIn(self, 0.01f, Tick);
        }
        Tick(ring);
    }
}

/// <summary>kazoo.qc: notes that slow down, look around and then dart at someone.</summary>
public sealed class Kazoo : Instrument
{
    public Kazoo() : base(QuakeWeaponId.Kazoo)
    {
        Damage = 12f;
        Refire = 0.25f;
        ManaCost = 5f;
        Speed = 150f;
        Kick = -1f;
        FireSound = "weapons/kazoo_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Vector3 way = QMath.Normalize(Scatter(v, Qc.Aim(c.Actor, v, org, Speed), 0.15f));
        Entity note = QuakeProjectileManager.Note(c.Actor, Id, org, way * Speed + new Vector3(0f, 0f, 20f), Damage, 3f, randomShare: 1f);
        float born = Qc.Time, seek = 0f, slow = Qc.Time + 0.1f;
        QuakeProjectileManager.Every(note, 0.05f, p =>
        {
            if (p.Enemy is not null) return;
            if (Qc.Time >= slow)
            {
                slow = Qc.Time + 0.1f;
                float speed = p.Velocity.Length();
                if (speed > 50f) p.Velocity -= p.Velocity * 0.125f;
            }
            if (Qc.Time < born + 1.75f || Qc.Time < seek) return;
            seek = Qc.Time + 0.15f;
            if (Qc.NearbyTarget(p, p.Owner, 500f, null, true) is not { } prey) return;
            p.Enemy = prey;
            p.Velocity = QMath.Normalize(Qc.Center(prey) - p.Origin) * 800f;
            p.Smb().Wait = Qc.Time + 5f;
        }, QuakeProjectileManager.CartoonBurst, 0.05f);
    }
}

/// <summary>mic.qc: one big note that breaks into a separate note for everyone in sight.</summary>
public sealed class Mic : Instrument
{
    public const int Most = 8;

    public Mic() : base(QuakeWeaponId.Mic)
    {
        Damage = 70f;
        Splash = 50f;
        Refire = 1.2f;
        ManaCost = 10f;
        Speed = 450f;
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.FireSound(actor, Qc.Random() < 0.1f ? "player_goat/death2.wav" : Qc.Pick("player_goat/death{0}.wav", 5), 1f, MusicPitch() * 0.9f);
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Entity big = QuakeProjectileManager.Launch(new Shot(actor, Id, org, Qc.Aim(actor, v, org, Speed) * Speed + new Vector3(0f, 0f, 20f))
        {
            ClassName = "tubanote", Look = QuakeProjectileId.BanjoMusic, Move = MoveType.Fly, Solid = Solid.Corpse, Damage = Damage, Life = 0.5f,
            Expire = Split,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, Damage * (1f + Qc.Random() * 0.2f), QuakeAmmo.Cells);
                Qc.RadiusDamage(p, p.Owner, Damage * 1.2f, p.Smb().DeathType, other);
                Split(p);
            },
        });
        big.Smb().Scale = 3f;
    }

    private void Split(Entity p)
    {
        if (p.Owner is { } owner)
        {
            int count = 0;
            foreach (Entity it in Qc.InRadius(p.Origin, 600f))
            {
                if (count >= Most) break;
                if (it == owner || !Qc.Damageable(it) || !Qc.IsMonster(it) && !Qc.IsPlayer(it) || !Qc.IsAlive(it) || !Qc.ValidTarget(it, owner)) continue;
                if (Qc.Hit(Qc.Trace(p.Origin, Qc.Center(it), p, MoveFilter.WorldOnly))) continue;
                count++;
                QuakeProjectileManager.Note(owner, Id, p.Origin, QMath.Normalize(Qc.Center(it) - p.Origin) * 500f, Splash, 2.5f, resistedAs: QuakeAmmo.Cells);
            }
        }
        QuakeProjectileManager.CartoonBurst(p);
    }
}

/// <summary>ocarina.qc: ice notes that freeze monsters for three seconds.</summary>
public sealed class Ocarina : Instrument
{
    public Ocarina() : base(QuakeWeaponId.Ocarina)
    {
        Damage = 20f;
        Refire = 0.33f;
        ManaCost = 5f;
        Speed = 450f;
        Kick = -2f;
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, "weapons/ocarina_music.wav", 1f, MusicPitch() * 0.8f);
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Vector3 dir = Scatter(v, Qc.Aim(c.Actor, v, org, Speed), 0.1f);
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org + Qc.RandomVec() * 10f, dir * Speed)
        {
            ClassName = "tubanote", Look = QuakeProjectileId.Ocarina, Solid = Solid.Corpse, Damage = Damage, Life = 3f,
            Expire = QuakeProjectileManager.CartoonBurst,
            Touch = static (p, other) =>
            {
                float damage = p.Smb().Dmg;
                if (Qc.Damageable(other))
                {
                    if (Qc.IsMonster(other)) Freeze.Start(other, Qc.HasEffect(other, QuakeStatusEffectId.Slowness) ? 10f : 3f);
                    float direct = damage * (1f + Qc.Random() * 0.2f);
                    if (Qc.ResistsExplosions(other)) direct *= 0.5f;
                    QuakeProjectileManager.HitDirect(p, other, direct, QuakeAmmo.Cells);
                }
                Qc.RadiusDamage(p, p.Owner, damage * 1.2f, p.Smb().DeathType, other);
                QuakeProjectileManager.CartoonBurst(p);
            },
        });
    }
}

/// <summary>
/// Freezing a monster solid. The monster's own thinking is put off and it stops where it is; afterwards it cannot be frozen
/// again for two seconds.
/// </summary>
public static class Freeze
{
    private sealed class Ice
    {
        public float Until, Immune;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Ice> Frozen = new();

    public static bool IsFrozen(Entity e) => Frozen.TryGetValue(e, out Ice? ice) && Qc.Time < ice.Until;

    public static bool Start(Entity monster, float seconds)
    {
        Ice ice = Frozen.GetOrCreateValue(monster);
        if (Qc.Time < ice.Immune || !Qc.IsAlive(monster) || (monster.Smb().Traits & TargetTraits.Boss) != 0) return false;
        ice.Until = Qc.Time + seconds;
        ice.Immune = ice.Until + 2f;
        MoveType was = monster.MoveType;
        EntityThink? think = monster.Think;
        monster.Velocity = Vector3.Zero;
        monster.MoveType = MoveType.Toss;
        monster.FrozenStat = 1;
        monster.Think = Thaw;
        monster.NextThink = ice.Until;
        return true;

        void Thaw(Entity self)
        {
            self.FrozenStat = 0;
            self.MoveType = was;
            self.Think = think;
            self.NextThink = Qc.Time + 0.1f;
        }
    }
}

/// <summary>otamatone.qc: a floating head that zaps whatever it passes.</summary>
public sealed class Otamatone : Instrument
{
    public Otamatone() : base(QuakeWeaponId.Otamatone)
    {
        Damage = 30f;
        Refire = 1f;
        ManaCost = 8f;
        Speed = 500f;
        Kick = -1f;
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, "weapons/otamatone_fire.wav", 1f, MusicPitch() * 1.2f);
        Axes v = c.View;
        Vector3 org = Bell(c, v);
        Smoke(c, org, v.F * 50f);
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed);
        float born = Qc.Time, zap = Qc.Time + 0.1f;
        Entity note = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, dir * Speed)
        {
            ClassName = "tubanote", Look = QuakeProjectileId.BanjoMusic, Solid = Solid.Trigger, Damage = Damage,
            Expire = QuakeProjectileManager.CartoonBurst,
            Touch = static (p, other) =>
            {
                float damage = p.Smb().Dmg;
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, damage * (1f + Qc.Random()));
                Qc.RadiusDamage(p, p.Owner, damage * 1.2f, p.Smb().DeathType, other);
                QuakeProjectileManager.CartoonBurst(p);
            },
        });
        QuakeProjectileManager.Every(note, 0.001f, p =>
        {
            // Bobs up and down 32 units: the vertical speed is the slope of 32 sin 4t.
            float t = Qc.Time - born;
            p.Velocity = dir * Speed + new Vector3(0f, 0f, 128f * MathF.Cos(4f * t));
            if (Qc.Time < zap) return;
            zap = Qc.Time + 0.2f;
            Qc.Effect(QuakeEffectId.OtamatoneFire, p.Origin);
            if (!Qc.InLiquid(p.Origin)) { QuakeProjectileManager.Arc(p, 200f, 15f, 3); return; }
            Qc.RadiusDamage(p, p.Owner, 70f, p.Smb().DeathType);
            Qc.Remove(p);
        }, QuakeProjectileManager.CartoonBurst, 0.001f);
    }
}

/// <summary>piano.qc: two hands, twelve chords.</summary>
public sealed class Piano : Instrument
{
    public Piano() : base(QuakeWeaponId.Piano)
    {
        Damage = 27f;
        Refire = 0.3f;
        ManaCost = 3f;
        Speed = 1400f;
    }

    protected internal override void Raised(WeaponContext c)
        => Qc.Sound(c.Actor, SoundChannel.WeaponAuto, Qc.Pick("weapons/piano_chord{0}.wav", 12), 0.3f);

    protected override void Fire(WeaponContext c)
    {
        bool left = Qc.Random() < 0.5f;
        Qc.FireSound(c.Actor, $"weapons/piano_chord{(left ? 1 : 7) + Qc.RandomInt(6)}.wav");
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.F * 12f - new Vector3(0f, 0f, 8f) + v.R * (left ? -8f : 8f);
        Vector3 velocity = v.F * Speed + v.U * 250f + v.R * (Qc.Crandom() * 20f);
        QuakeProjectileManager.Note(c.Actor, Id, org, velocity, Damage, 2.5f, QuakeProjectileId.PianoMusic, MoveType.Bounce);
    }
}

/// <summary>speaknspell.qc: throws the alphabet for as long as the button is held. After Z everything comes at once.</summary>
public sealed class SpeakNSpell : QuakeWeaponBase
{
    public SpeakNSpell() : base(QuakeWeaponId.Speaknspell)
    {
        Damage = 15f;
        Refire = 0.2f;
        ManaCost = 1f;
        Speed = 600f;
    }

    protected internal override void Raised(WeaponContext c) => Qc.FireSound(c.Actor, "weapons/speaknspell_startup.wav");

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire && c.Held && c.Count is > 0 and < 26) { c.Count = 0; c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.2f); }
        base.Think(c, fire, alt);
    }

    protected override void Fire(WeaponContext c)
    {
        int letter = c.Count;
        Qc.FireSound(c.Actor, $"weapons/speaknspell_{(char)('a' + letter)}.wav");
        Axes v = c.View;
        Vector3 velocity = Qc.ViewAngles(c.Actor).X == 0f
            ? Qc.Aim(c.Actor, v, c.ShotOrigin(v), 10000f) * Speed + new Vector3(0f, 0f, 200f)
            : v.F * Speed + v.U * 300f + v.R * (Qc.Crandom() * 50f) + v.U * (Qc.Crandom() * 50f);
        Throw(c.Actor, letter, velocity);
        c.Count = letter + 1;
        if (c.Count < 26) return;
        // The machine rattles and spills every letter.
        c.Count = 0;
        c.AttackFinished = Qc.Time + 1.2f;
        c.After(0.4f, () =>
        {
            Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "weapons/speaknspell_allkeys.wav");
            Axes w = c.View;
            for (int i = 0; i < 26; i++)
                Throw(c.Actor, Qc.RandomInt(26), w.F * Speed + w.U * 200f + w.R * (Qc.Crandom() * 200f) + w.U * (Qc.Crandom() * 200f));
        });
    }

    private void Throw(Entity owner, int letter, Vector3 velocity)
        => QuakeProjectileManager.Launch(new Shot(owner, Id, owner.Origin + new Vector3(0f, 0f, 12f), velocity)
        {
            ClassName = "grenade", Look = (QuakeProjectileId)((int)QuakeProjectileId.LetterA + letter), Move = MoveType.Bounce, Damage = Damage, Life = 1.5f,
            Expire = QuakeProjectileManager.CartoonBurst,
            Touch = static (p, other) =>
            {
                if (!Qc.Damageable(other)) return;
                QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                QuakeProjectileManager.CartoonBurst(p);
            },
        });
}

/// <summary>tuba.qc: a blast around the player, and a note that arcs over walls onto a target.</summary>
public sealed class Tuba : Instrument
{
    public Tuba() : base(QuakeWeaponId.Tuba)
    {
        Damage = 30f;
        Splash = 110f;
        ManaCost = 7f;
        Speed = 600f;
        Kick = -2f;
        FireSound = "weapons/tuba_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.RadiusDamage(actor, actor, Splash, DeathType, actor);
        Axes v = c.View;
        Vector3 org = Qc.Trace(actor.Origin, c.Eye + v.U * 10f + v.R * 5f + v.F * 14f, actor).EndPos;
        Smoke(c, org, v.U * 100f);
        QuakeProjectileManager.Note(actor, Id, org, Lob(actor, v, org), Damage, 2.5f, move: MoveType.Toss, resistedAs: QuakeAmmo.Rockets);
    }

    private static Vector3 Lob(Entity actor, Axes v, Vector3 org)
    {
        List<Entity> targets = [.. Qc.InRadius(actor.Origin, 1000f).Where(it => it != actor && (Qc.IsPlayer(it) || Qc.IsMonster(it)) && Qc.IsAlive(it)
            && Vector3.Dot(QMath.Normalize(it.Origin - actor.Origin), v.F) > 0.1f && Qc.ValidTarget(it, actor))];
        if (targets.Count == 0) return v.F * 200f + v.U * 600f;
        Vector3 to = targets[Qc.RandomInt(targets.Count)].Origin;
        float room = 0.75f * (org - Qc.Trace(org, org + new Vector3(0f, 0f, 65535f), actor, MoveFilter.WorldOnly).EndPos).Length();
        return Arc(org, to, MathF.Min(room, 0.75f * (to - org).Length()));
    }

    /// <summary><c>tuba_calc_arc</c>: the throw that rises <paramref name="height"/> above the higher end and comes down on the target.</summary>
    internal static Vector3 Arc(Vector3 org, Vector3 to, float height)
    {
        float gravity = Deployed.Gravity;
        Vector3 flat = to - org;
        float rise = flat.Z;
        flat.Z = 0f;
        float peak = MathF.Max(1f, MathF.Abs(height) + MathF.Max(0f, rise));
        float up = MathF.Sqrt(2f * gravity * peak);
        float time = (up + MathF.Sqrt(MathF.Max(0f, up * up - 2f * gravity * rise))) / gravity;
        return flat / MathF.Max(0.05f, time) + new Vector3(0f, 0f, up);
    }
}

/// <summary>violin.qc: ten rising notes that make their victims float.</summary>
public sealed class Violin : Instrument
{
    public const int Notes = 10;

    public Violin() : base(QuakeWeaponId.Violin)
    {
        Damage = 18f;
        Refire = 1.2f;
        ManaCost = 8f;
        Speed = 500f;
        Kick = -2f;
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        if (Qc.Random() < 0.2f) Qc.FireSound(actor, "weapons/violin_misfire.wav");
        else Qc.FireSound(actor, "weapons/violin_fire.wav", 1f, 1f / MathF.Min(1.15f, MathF.Max(0.85f, Qc.Random() * 2f)));
        Axes v = c.View;
        Vector3 org = Bell(c, v), dir = Qc.Aim(actor, v, org, Speed);
        Smoke(c, org, v.F * 50f);
        for (int i = 0; i < Notes; i++)
        {
            QuakeProjectileManager.Launch(new Shot(actor, Id, org + Qc.RandomVec() * 10f - v.R * 4f, Scatter(v, dir, 0.1f) * Speed)
            {
                ClassName = "tubanote", Look = QuakeProjectileId.ViolinMusic, Move = MoveType.Toss, Gravity = -1f, Solid = Solid.Corpse, Damage = Damage,
                Expire = QuakeProjectileManager.CartoonBurst,
                Touch = static (p, other) =>
                {
                    float damage = p.Smb().Dmg;
                    if (Qc.Damageable(other))
                    {
                        if (other.OnGround) StatusEffectManager.Extend(other, QuakeStatusEffectId.Levitation, 5f);
                        QuakeProjectileManager.HitDirect(p, other, damage * (1f + Qc.Random() * 0.2f));
                    }
                    Qc.RadiusDamage(p, p.Owner, damage * 1.2f, p.Smb().DeathType, other);
                    QuakeProjectileManager.CartoonBurst(p);
                },
            });
        }
    }
}
