using System.Numerics;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>The passives that act by themselves: <c>W_Passives</c> every tick, and the ones a kill sets off.</summary>
public static class QuakePassives
{
    private const int EfStardust = 2048;

    /// <summary>One server tick for a living player: the sidearm, the fireball launcher and the aura.</summary>
    public static void Tick(Entity player)
    {
        SmbState s = player.Smb();
        if (s.Passives == QuakePassive.None || !Qc.IsAlive(player)) return;
        player.Effects &= ~EfStardust;
        if (Qc.HasEffect(player, QuakeStatusEffectId.Invisibility)) return;
        if (Qc.HasPassive(player, QuakePassive.PulseRifle) && Qc.Time >= s.PassivePulseTime)
        {
            s.PassivePulseTime = Qc.Time + 1f;
            Axes v = Qc.View(player);
            if (Qc.NearbyTarget(player, player, 500f, v.F) is { } target) FirePulse(player, target, v);
        }
        if (Qc.HasPassive(player, QuakePassive.Fireball) && Qc.Time >= s.PassiveFireballTime)
        {
            s.PassiveFireballTime = Qc.Time + 2f;
            if (Qc.NearbyTarget(player, player, 500f, Qc.View(player).F) is { } target)
            {
                Qc.Sound(player, SoundChannel.Auto, "items/fireball_fire.wav");
                QuakeProjectileManager.Fireball(player, QuakeWeaponId.None, player.Origin, QMath.Normalize(target.Origin - player.Origin), 500f);
            }
        }
        if (!Qc.HasPassive(player, QuakePassive.Aura)) return;
        player.Effects |= EfStardust;
        if (Qc.Time < s.PassiveAuraTime) return;
        s.PassiveAuraTime = Qc.Time + 0.25f;
        foreach (Entity it in Qc.InRadius(player.Origin, 80f))
            if (it != player && Qc.Health(it) > 0f) Qc.Damage(it, player, player, 15f, QuakeDamageRules.Prefix + "aura");
    }

    private static void FirePulse(Entity player, Entity target, in Axes v)
    {
        Qc.Sound(player, SoundChannel.Auto, "weapons/pulse/pulshot1.wav", 0.5f);
        Vector3 org = player.Origin + v.R * 16f + new Vector3(0f, 0f, 8f);
        QuakeProjectileManager.Launch(new Shot(player, QuakeWeaponId.None, org, QMath.Normalize(target.Origin - org) * 1000f)
        {
            ClassName = "pulse", Look = QuakeProjectileId.PassivePulserifle, DeathType = QuakeDamageRules.Prefix + "pulserifle",
            Touch = static (p, other) =>
            {
                QuakeProjectileManager.HitDirect(p, other, 20f + Qc.Random() * 7f, QuakeAmmo.Cells);
                Qc.SoundAt(p.Origin, "enforcer/enfstop.wav");
                Qc.Remove(p);
            },
        });
    }

    internal static void OnKill(Entity victim, Entity attacker)
    {
        if (!Qc.IsMonster(victim) && !Qc.IsPlayer(victim)) return;
        if (Qc.HasPassive(attacker, QuakePassive.Boomer))
        {
            Entity blast = Qc.Spawn("explosion", victim.Origin, attacker);
            Qc.ThinkIn(blast, 0.1f, self =>
            {
                Qc.RadiusDamage(self, attacker, Math.Clamp(victim.MaxHealth * 0.7f, 20f, 100f), QuakeDamageRules.Prefix + "boomer", attacker);
                Qc.Explosion(self.Origin);
                Qc.Remove(self);
            });
        }
        if (!Qc.HasPassive(attacker, QuakePassive.Electrifying)) return;
        Qc.Effect(QuakeEffectId.Electrify, victim.Origin);
        foreach (Entity it in Qc.InRadius(victim.Origin, 200f))
        {
            if (it == attacker || it == victim || !Qc.IsAlive(it) || !Qc.CanDamage(it, victim.Origin, victim)) continue;
            Qc.Lightning(victim.Origin, Qc.Center(it));
            Qc.Damage(it, victim, attacker, 40f, DeathTypeDischarge);
        }
    }

    private static readonly string DeathTypeDischarge
        = VortexArena.Common.Gameplay.Damage.DeathTypes.WithHitType(QuakeDamageRules.Prefix + "electrify", QuakeDamageRules.Discharge);
}
