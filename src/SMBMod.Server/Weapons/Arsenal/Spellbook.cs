using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

public enum Spell { Sword, Frost, IceCannon, Voreling, BoneShard, Curse, Explosion, Serpent }

/// <summary>
/// spellbook.qc: eight spells, most of them runes drawn on the floor (at most two of a kind per player). The other button
/// turns the page, backwards while crouching.
/// </summary>
public sealed class Spellbook : QuakeWeaponBase
{
    public const string RuneClass = "rune";
    public const int RuneLimit = 2;
    public const float ShieldMana = 10f;
    private static readonly float[] Costs = [5f, 30f, 2f, 30f, 20f, 30f, 20f, 25f];
    private static readonly Vector3 RuneMins = new(-48f, -48f, 0f), RuneMaxs = new(48f, 48f, 4f);

    public Spellbook() : base(QuakeWeaponId.Spellbook)
    {
        Damage = 40f;
        Splash = 15f;
        Refire = 0.66f;
        ManaCost = 2f;
    }

    public static float CostOf(Spell spell) => Costs[(int)spell];

    /// <summary>The player's runes of one spell that still lie on the floor.</summary>
    public static List<Entity> Runes(Entity owner, Spell spell)
        => [.. Api.Entities.FindByClass(RuneClass).Where(r => !r.IsFreed && r.Owner == owner && r.Smb().Cnt == (float)spell)];

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        Entity actor = c.Actor;
        SmbState s = actor.Smb();
        // The shield lasts for as long as the book stays in the hand.
        if (c.Linked is { IsFreed: false } shield) shield.Smb().Wait = Qc.Time + 20f;
        if (alt && Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.5f;
            bool back = actor.Maxs.Z < 40f && Qc.IsPlayer(actor) && actor.ViewOfs.Z < 20f;
            s.CurrentSpell = (s.CurrentSpell + (back ? 7 : 1)) % 8;
            c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.5f);
            Qc.Sound(actor, SoundChannel.WeaponAuto, "weapons/page_flip.wav");
            return;
        }
        if (!fire || !c.Ready) return;
        var spell = (Spell)s.CurrentSpell;
        if (!HasMana(c, CostOf(spell)) && !(spell == Spell.BoneShard && Runes(actor, spell).Count != 0)) return;
        switch (spell)
        {
            case Spell.Sword: SwingSword(c); return;
            case Spell.IceCannon: Freeze(c); return;
            case Spell.BoneShard: Bones(c); return;
        }
        if (Draw(c, spell) is not { } rune) return;
        switch (spell)
        {
            case Spell.Frost: Qc.ThinkIn(rune, 1.5f, self => Cyclone(self, Qc.Time + 6f)); break;
            case Spell.Voreling: Qc.ThinkIn(rune, 2f, SummonVorelings); break;
            case Spell.Curse: Qc.ThinkIn(rune, 2f, self => LayCurse(self)); break;
            case Spell.Explosion:
                rune.Smb().Pos1 = rune.Origin;
                Qc.ThinkIn(rune, 0.33f, self => Rise(self, Qc.Time + 22f));
                break;
            case Spell.Serpent: Qc.ThinkIn(rune, 1.5f, self => HealAround(self, Qc.Time + 10f)); break;
        }
    }

    /// <summary>Puts a rune on the floor where a thrown one would land; null when there is no room or too many lie there.</summary>
    private static Entity? Draw(WeaponContext c, Spell spell)
    {
        Entity actor = c.Actor;
        Vector3 from = c.ShotOrigin(c.View);
        if (Runes(actor, spell).Count >= RuneLimit || !Deployed.Toss(from, c.View.F * 600f, RuneMins, RuneMaxs, actor, out Vector3 at)
            || (at - from).Length() < 32f)
        {
            c.AttackFinished = Qc.Time + 0.2f;
            return null;
        }
        Qc.TakeMana(actor, CostOf(spell));
        c.Prepare(0.66f);
        at = Api.Trace.Trace(at + Vector3.UnitZ, RuneMins, RuneMaxs, at - new Vector3(0f, 0f, 2048f), MoveFilter.NoMonsters, actor).EndPos;
        Entity rune = Qc.Spawn(RuneClass, at + new Vector3(0f, 0f, 4f), actor);
        rune.Smb().Cnt = (float)spell;
        rune.Smb().ClipGroup = actor.Smb().ClipGroup;
        rune.Smb().DeathType = Qc.DeathTypeOf(QuakeWeaponId.Spellbook);
        rune.Angles = new Vector3(90f, 90f, 0f);
        Api.Entities.SetModel(rune, spell switch
        {
            Spell.Frost => "progs/ice_rune.spr", Spell.Voreling => "progs/voreling_rune.spr", Spell.BoneShard => "progs/bone_rune.spr",
            Spell.Serpent => "progs/healing_rune.spr", _ => "progs/fire_rune.spr",
        });
        Api.Entities.SetSize(rune, RuneMins, RuneMaxs);
        Qc.FireSound(actor, "weapons/rune_cast.wav");
        if (spell != Spell.Explosion)
            Qc.Effect(spell is Spell.Voreling or Spell.Curse ? QuakeEffectId.RunePuffRed : QuakeEffectId.RunePuffBlue, rune.Origin);
        return rune;
    }

    // ---- sword and shield ---------------------------------------------------------------------------------------------

    private void SwingSword(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.TakeMana(actor, CostOf(Spell.Sword));
        c.Prepare(Refire);
        Qc.FireSound(actor, "weapons/rune_cast.wav");
        Entity sword = Qc.Spawn("spell_sword", c.Eye + c.View.F * 48f, actor);
        Api.Entities.SetModel(sword, "progs/spell_sword.mdl");
        sword.Angles = Qc.ViewAngles(actor);
        Qc.RemoveAfter(sword, 3f);
        HashSet<Entity> hit = [];
        for (int i = 0; i < 10; i++)
        {
            int line = i;
            c.After(0.5f + 0.015f * i, () =>
            {
                if (line == 0) Qc.FireSound(actor, "weapons/sword_swing.wav");
                Axes v = c.View;
                float factor = (1f - line / 10f) * 2f - 1f;
                TraceResult t = Qc.Trace(c.Eye, c.Eye + v.F * 160f + (v.U * 50f + v.R * 160f) * factor, actor);
                if (t.Ent is not { } target || !Qc.Damageable(target) || !hit.Add(target)) return;
                Qc.MeleeHitSound(target);
                Qc.Blood(target, t.EndPos, Vector3.Zero, Damage);
                Qc.Damage(target, actor, actor, Damage, DeathType);
            });
        }
        if (c.Linked is { IsFreed: false } || !HasMana(c, ShieldMana)) return;
        Qc.TakeMana(actor, ShieldMana);
        Entity shield = Qc.Spawn("spell_shield", c.Eye, actor);
        Api.Entities.SetModel(shield, "progs/spell_shield.mdl");
        shield.Smb().Wait = Qc.Time + 20f;
        c.Linked = shield;
        Guard(shield);
    }

    private static void Guard(Entity shield)
    {
        if (shield.Owner is not { } owner || !Qc.IsAlive(owner) || Qc.Time >= shield.Smb().Wait)
        {
            if (shield.Owner is { IsFreed: false } former) former.Smb().SpellShieldUntil = 0f;
            Qc.Remove(shield);
            return;
        }
        owner.Smb().SpellShieldUntil = Qc.Time + 0.15f;
        Axes v = Qc.View(owner);
        Api.Entities.SetOrigin(shield, owner.Origin + owner.ViewOfs + v.F * 32f - v.R * 16f);
        shield.Angles = Qc.ViewAngles(owner);
        Qc.ThinkIn(shield, 0.02f, Guard);
    }

    // ---- frost --------------------------------------------------------------------------------------------------------

    private static void Cyclone(Entity rune, float until)
    {
        if (Gone(rune, until)) return;
        List<Entity> inside = [];
        Api.Entities.FindInBox(rune.Origin + new Vector3(-40f, -40f, 0f), rune.Origin + new Vector3(40f, 40f, 48f), inside);
        foreach (Entity it in inside)
        {
            if (!Qc.IsPlayer(it) && !Qc.IsMonster(it) || !Qc.IsAlive(it)) continue;
            SmbState s = it.Smb();
            if ((s.Traits & (TargetTraits.Boss | TargetTraits.Decoy | TargetTraits.Stationary)) != 0) continue;
            if (s.NextHit.TryGetValue(QuakeWeaponId.Spellbook, out float next) && Qc.Time < next) continue;
            bool enemy = it != rune.Owner && Qc.ValidTarget(it, rune.Owner);
            s.NextHit[QuakeWeaponId.Spellbook] = Qc.Time + (enemy ? 1.5f : 0.75f);
            it.Velocity.Z += Qc.IsMonster(it) ? 560f * 100f / MathF.Max(1f, (it.Maxs - it.Mins).Length()) : 560f;
            Qc.LeaveGround(it);
            Qc.HitSound(it, "ambience/windfly.wav");
            if (enemy) Qc.Damage(it, rune, rune.Owner, 50f, rune.Smb().DeathType);
        }
        if (Qc.Time >= rune.Smb().Delay)
        {
            rune.Smb().Delay = Qc.Time + 0.5f;
            Qc.Effect(QuakeEffectId.RuneCyclone, rune.Origin);
        }
        Qc.ThinkIn(rune, 0.05f, self => Cyclone(self, until));
    }

    private void Freeze(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.TakeMana(actor, CostOf(Spell.IceCannon));
        c.Prepare(0.1f);
        if (Qc.Time >= c.Time1)
        {
            c.Time1 = Qc.Time + 0.5f;
            Qc.FireSound(actor, "ambience/windfly.wav");
        }
        Axes v = c.View;
        Vector3 org = c.Eye - new Vector3(0f, 0f, 8f);
        TraceResult t = Api.Trace.Trace(org, new Vector3(-8f), new Vector3(8f), org + v.F * 300f, MoveFilter.Normal, actor);
        Qc.Effect(QuakeEffectId.RuneFrostRegen, org + v.F * 16f, v.F * 300f);
        if (t.Ent is not { } target || !Qc.Damageable(target) || !Qc.ValidTarget(target, actor)) return;
        StatusEffectManager.Extend(target, QuakeStatusEffectId.Slowness, 3f);
        if (target.Solid != Solid.Bsp && (target.Smb().Traits & (TargetTraits.Boss | TargetTraits.Stationary)) == 0)
            target.Velocity = v.F * (256f * 100f / MathF.Max(1f, (target.Maxs - target.Mins).Length()));
        Qc.Damage(target, actor, actor, 5f, DeathType);
    }

    // ---- helpers from the rune ----------------------------------------------------------------------------------------

    private static void SummonVorelings(Entity rune)
    {
        Qc.SoundAt(rune.Origin, "weapons/summon_vorelings.wav");
        if (rune.Owner is { } owner)
        {
            string kind = owner.Smb().SpellAlternate || Qc.Random() <= 0.2f ? "monster_goatling" : "monster_voreling";
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = rune.Origin + new Vector3((i & 1) == 0 ? 64f : -64f, (i & 2) == 0 ? 64f : -64f, 24f);
                Entity? ally = Qc.SummonAlly?.Invoke(kind, at, owner);
                if (ally is null) continue;
                ally.Smb().Charmer = owner;
                ally.SetResourceExplicit(ResourceType.Health, 100f);
            }
        }
        Bishop.Fade(rune, 0.5f);
    }

    /// <summary>The bone rune gathers up to twenty bones; every further attack throws one of them.</summary>
    private void Bones(WeaponContext c)
    {
        Entity actor = c.Actor;
        Entity? rune = Runes(actor, Spell.BoneShard).Find(r => (r.Origin - actor.Origin).Length() < 1000f);
        if (rune is null)
        {
            if (c.Held && c.Flag) return; // still holding the button from throwing
            if (Runes(actor, Spell.BoneShard).Count != 0 || !HasMana(c, CostOf(Spell.BoneShard))) return;
            c.Flag = false;
            if (Draw(c, Spell.BoneShard) is not { } drawn) return;
            c.AttackFinished = Qc.Time + 1.2f;
            drawn.Smb().Wait = Qc.Time + 21f;
            Qc.ThinkIn(drawn, 1f, self =>
            {
                Qc.SoundAt(self.Origin, "weapons/skel_rune.wav");
                Gather(self);
            });
            return;
        }
        SmbState s = rune.Smb();
        c.AttackFinished = Qc.Time + 0.05f;
        if (s.Dmg < 1f) return;
        c.Flag = true;
        s.Dmg--;
        s.Wait = Qc.Time + 20f;
        Vector3 from = rune.Origin + new Vector3(Qc.Crandom() * 64f, Qc.Crandom() * 64f, 16f + Qc.Random() * 32f);
        Vector3 aim = Qc.Trace(c.Eye, c.Eye + c.View.F * 8192f, actor).EndPos;
        Qc.FireSound(actor, "weapons/punch_ice2.wav");
        ShootBone(actor, from, QMath.Normalize(aim - from));
    }

    private static void Gather(Entity rune)
    {
        SmbState s = rune.Smb();
        if (Gone(rune, s.Wait)) return;
        s.Dmg = MathF.Min(20f, s.Dmg + 1f); // the bones hovering over the rune
        Qc.ThinkIn(rune, 0.15f, Gather);
    }

    private static Entity ShootBone(Entity owner, Vector3 from, Vector3 dir)
        => QuakeProjectileManager.Spike(owner, QuakeWeaponId.Spellbook, from, dir, 18f, 1000f, "spell_bone", QuakeProjectileId.BiogunBoneshard, "", 5f);

    // ---- curse --------------------------------------------------------------------------------------------------------

    private static void LayCurse(Entity rune)
    {
        Entity owner = rune.Owner!;
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = Deployed.Floor(rune.Origin + new Vector3(Qc.Crandom() * 64f, Qc.Crandom() * 64f, 16f));
            Entity flame = Qc.Spawn("curse_flame", at, owner);
            Api.Entities.SetModel(flame, "progs/quake_flame2.mdl");
            flame.Smb().DeathType = rune.Smb().DeathType;
            flame.Smb().ClipGroup = rune.Smb().ClipGroup;
            float until = Qc.Time + 17f + 2f * Qc.Random();
            Qc.ThinkIn(flame, 0.05f, self => Burn(self, until));
        }
        Entity post = Qc.Spawn("skull_post", rune.Origin, owner);
        post.Smb().DeathType = rune.Smb().DeathType;
        post.Smb().ClipGroup = rune.Smb().ClipGroup;
        bool skulls = Qc.Random() < 0.5f;
        Api.Entities.SetModel(post, skulls ? "progs/skull_pike_1.mdl" : "progs/skull_pike_2.mdl");
        float end = Qc.Time + 20f;
        Qc.ThinkIn(post, 2f, self => Haunt(self, skulls, end));
        Bishop.Fade(rune, 0.5f);
    }

    private static void Burn(Entity flame, float until)
    {
        if (Gone(flame, until)) return;
        List<Entity> inside = [];
        Api.Entities.FindInBox(flame.Origin + new Vector3(-16f, -16f, 0f), flame.Origin + new Vector3(16f, 16f, 32f), inside);
        bool any = false;
        foreach (Entity it in inside)
        {
            if (it == flame.Owner || !Qc.Damageable(it) || !Qc.ValidTarget(it, flame.Owner) || it.Smb().IsProjectile) continue;
            Qc.Damage(it, flame, flame.Owner, 7f, flame.Smb().DeathType);
            any = true;
        }
        Qc.ThinkIn(flame, any ? 0.333f : 0.05f, self => Burn(self, until));
    }

    private static void Haunt(Entity post, bool skulls, float until)
    {
        if (Gone(post, until)) return;
        Entity owner = post.Owner!;
        if (Qc.NearbyTarget(post, owner, 800f) is { } prey)
        {
            Vector3 from = post.Origin + new Vector3(0f, 0f, skulls ? 52f : 48f);
            Vector3 dir = QMath.Normalize(Qc.Center(prey) - from);
            if (!skulls)
            {
                Qc.HitSound(post, "weapons/punch_ice2.wav");
                ShootBone(owner, from, dir);
            }
            else
            {
                Qc.HitSound(post, "weapons/skull_attack.wav");
                Entity skull = QuakeProjectileManager.Launch(new Shot(owner, QuakeWeaponId.Spellbook, from, dir * 600f)
                {
                    ClassName = "curse_skull", Model = "progs/skull.mdl", Damage = 40f,
                    Touch = static (p, other) =>
                    {
                        if (Qc.IsUndead(other)) QuakeProjectileManager.HitDirect(p, other, 110f);
                        QuakeProjectileManager.Explode(p, p.Smb().Dmg, p.Owner);
                    },
                });
                skull.Enemy = prey;
                skull.Smb().Speed = 450f;
                QuakeProjectileManager.Every(skull, 0.05f, static p =>
                {
                    if (p.Enemy is { } target && Qc.IsAlive(target)) QuakeProjectileManager.Steer(p, target);
                });
            }
        }
        Qc.ThinkIn(post, 2f, self => Haunt(self, skulls, until));
    }

    // ---- meteors and healing ------------------------------------------------------------------------------------------

    private void Rise(Entity rune, float until)
    {
        if (Gone(rune, until)) return;
        SmbState s = rune.Smb();
        Vector3 next = rune.Origin + new Vector3(0f, 0f, 80f);
        bool up = next.Z - s.Pos1.Z >= 1200f || Qc.Hit(Qc.Trace(rune.Origin, next + new Vector3(0f, 0f, 16f), rune, MoveFilter.WorldOnly));
        if (!up)
        {
            Api.Entities.SetOrigin(rune, next);
            Qc.ThinkIn(rune, 0.1f, self => Rise(self, until));
            return;
        }
        int count = 1 + Qc.RandomInt(3);
        for (int i = 0; i < count; i++)
        {
            Vector3 from = rune.Origin + new Vector3(Qc.Crandom() * 96f, Qc.Crandom() * 96f, -8f);
            Vector3 to = s.Pos1 + new Vector3(Qc.Crandom() * 96f, Qc.Crandom() * 96f, 0f);
            float scale = MathF.Max(0.25f, Qc.Random());
            Entity meteor = QuakeProjectileManager.Launch(new Shot(rune.Owner!, Id, from, QMath.Normalize(to - from) * 500f)
            {
                ClassName = "spell_meteor", Look = QuakeProjectileId.SpellbookMeteor, Damage = Splash * scale,
                Touch = static (p, other) =>
                {
                    float damage = p.Smb().Dmg;
                    if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, damage * (1f + Qc.Random() * 0.2f));
                    Qc.RadiusDamage(p, p.Owner, damage * 1.2f, p.Smb().DeathType, other);
                    Qc.Effect(QuakeEffectId.RuneMeteorImpact, p.Origin);
                    Qc.Remove(p);
                },
            });
            meteor.Smb().Scale = scale;
            Qc.Sound(meteor, SoundChannel.WeaponSingle, "weapons/launch_fireball.wav", 0.5f);
        }
        Qc.ThinkIn(rune, 0.1f, self => Rise(self, until));
    }

    private static void HealAround(Entity rune, float until)
    {
        if (Gone(rune, until)) return;
        Qc.Effect(QuakeEffectId.RuneHeal, rune.Origin);
        foreach (Entity it in Qc.InRadius(rune.Origin, 64f))
        {
            if (!Deployed.Friend(it, rune.Owner) || Qc.Health(it) >= 150f) continue;
            Qc.Heal(it, 1f, true);
            it.Smb().HealthRotCheck = MathF.Max(it.Smb().HealthRotCheck, Qc.Time + 2f);
        }
        Qc.ThinkIn(rune, 0.1f, self => HealAround(self, until));
    }

    private static bool Gone(Entity e, float until)
    {
        if (Qc.Time < until && e.Owner is { IsFreed: false }) return false;
        Bishop.Fade(e, 0.5f);
        return true;
    }
}
