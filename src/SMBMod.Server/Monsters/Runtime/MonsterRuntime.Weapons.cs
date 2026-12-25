#nullable disable warnings
using System.Numerics;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters;

/// <summary>Weapons in the hands of monsters, the Star in the hands of players, and the shots several monsters share.</summary>
internal static partial class MonsterRuntime
{
    // ---- the hand that holds the weapon ---------------------------------------------------------------------------------

    private static readonly List<Ent> Hands = [];

    internal static EntitySlot WeaponEntity => Slot.Weapon;

    internal static void WepSetAnim(Ent hand, float frame, Action<Ent> next)
    {
        hand.MFrame = frame;
        hand.WeaponThink = next;
        hand.WeaponNextthink = Time + 0.1f;
        if (IsPlayer(hand.Owner) && !Hands.Contains(hand)) Hands.Add(hand);
    }

    internal static void WepGenericShot1(Ent hand)
    {
        WepSetAnim(hand, 1, static h => WepSetAnim(h, 2, WReady));
        hand.Owner.Effects |= EfMuzzleflash;
    }

    internal static void WReady(Ent hand)
    {
        hand.WeaponThink = null;
        hand.WeaponNextthink = 0f;
        hand.MiscBulletcounter = 0f;
        hand.MFrame = 0f;
    }

    /// <summary>Runs the attack steps of players who use the power of a monster.</summary>
    internal static void RunHands()
    {
        for (int i = Hands.Count - 1; i >= 0; i--)
        {
            Ent hand = Hands[i];
            Ent owner = hand.Owner;
            if (!owner || owner.Health <= 0f || owner.MWeapon != QuakeWeaponId.Star)
            {
                WReady(hand);
                Hands.RemoveAt(i);
                continue;
            }
            if (hand.WeaponThink is not { } step) Hands.RemoveAt(i);
            else if (Time + FrameTime * 0.5f >= hand.WeaponNextthink) step(hand);
        }
    }

    internal static void WeaponPrepareattack(QuakeWeaponId weapon, Ent actor, EntitySlot hand, float attackTime)
    {
        if (IsPlayer(actor)) QuakeWeaponRegistry.Context(actor.Host, 0).Prepare(attackTime);
        else actor.WeaponAttackFinished = Time + attackTime;
    }

    internal static bool AttackPressed(Ent actor) => actor.Button0;
    /// <summary>The host animates players itself.</summary>
    internal static void PlayerShot1(Ent actor) { }
    internal static void PlayerAxe1(Ent actor) { }

    // ---- what is in a hand ------------------------------------------------------------------------------------------------

    internal static IEnumerable<QuakeWeaponId> AllWeapons => QuakeWeaponRegistry.All.Select(static weapon => weapon.Id);
    internal static int WeaponFlags(QuakeWeaponId weapon) => (int)QuakeWeapons.Get(weapon).Flags;
    internal static string WeaponName(QuakeWeaponId weapon) => QuakeWeapons.Get(weapon).DisplayName;
    internal static QuakeAmmo WeaponAmmo(QuakeWeaponId weapon) => QuakeWeapons.Get(weapon).Ammo;

    internal static bool WeaponHasAmmo(QuakeWeaponId weapon, Ent actor)
        => QuakeWeaponRegistry.Get(weapon)?.HasAmmo(QuakeWeaponRegistry.Context(actor.Host, 0)) == true;

    /// <summary>One tick of a weapon that a monster holds.</summary>
    internal static void WeaponThink(QuakeWeaponId weapon, Ent actor, bool fire)
    {
        if (QuakeWeaponRegistry.Get(weapon) is { } held) QuakeWeaponRegistry.Drive(held, actor.Host, fire, false);
    }

    internal static QuakeWeaponId BestWeapon(Ent actor, EntitySlot hand) => QuakeWeaponRegistry.Best(actor.Host);

    internal static void SwitchWeapon(Ent actor, QuakeWeaponId weapon, EntitySlot hand)
    {
        if (IsPlayer(actor)) QuakeWeaponRegistry.Select(actor.Host, weapon, force: true);
        else actor.MWeapon = weapon;
    }

    internal static void InventoryAdd(QuakeWeaponId weapon, Ent actor, float mode)
    {
        if (IsPlayer(actor)) QuakeWeaponRegistry.Give(actor.Host, weapon, ammo: false);
        else actor.Host.Smb().Owned.Add(weapon);
    }

    internal static void InventoryRemove(QuakeWeaponId weapon, Ent actor, float mode)
    {
        if (IsPlayer(actor)) QuakeWeaponRegistry.Take(actor.Host, weapon);
        else actor.Host.Smb().Owned.Remove(weapon);
    }

    internal static void NotifyWeaponStolen(Ent victim, string weapon) => CenterPrint(victim, $"A gremlin stole your {weapon}!");

    internal static void SuperDamageSound(Ent self)
    {
        if (!StatusActive(QuakeStatusEffectId.Quad, self) || self.SuperSound >= Time) return;
        self.SuperSound = Time + 1f;
        PlaySound(self, ChPlayer, "items/damage3.wav", 1, AttnNorm);
    }

    internal static Vector3 WShotorg(Ent actor, EntitySlot hand) => Qc.ShotOrigin(actor.Host, new Axes(v_forward, v_right, v_up));

    /// <summary>The look of somebody, for a decoy.</summary>
    internal static string GetPlayermodel(Ent player) => player && player.Model.Length != 0 ? player.Model : "progs/player.mdl";

    // ---- parrying ---------------------------------------------------------------------------------------------------------

    /// <summary>The blow of <paramref name="self"/> meets a parry: both reel.</summary>
    internal static bool WParry(Ent self, Ent targ)
    {
        if (!self || !targ || !Qc.Parry(self.Host, targ.Host)) return false;
        Reel(self, targ);
        Reel(targ, self);
        return true;

        static void Reel(Ent who, Ent other)
        {
            who.PainFinished = Time;
            who.AttackFinished = Max(who.AttackFinished, Time + 1f);
            who.StartPain(other, 0f, DeathType.Generic);
        }
    }

    internal static void WParryTrigger(Ent self, float seconds)
    {
        if (seconds == 0f) Qc.OpenParry(self.Host);
        else self.Host.Smb().ParryTime = Time + seconds;
    }

    // ---- picking things up ------------------------------------------------------------------------------------------------

    internal static bool CanTouchItem(Ent item, Ent toucher)
        => IsPlayer(toucher) && toucher.Health > 0f && toucher.Deadflag == DeadNo && item.Exptime == 0f
            && !StatusActive(QuakeStatusEffectId.NoPickups, toucher);

    /// <summary>A heart that a monster left behind; type 2 may go beyond the usual limit.</summary>
    internal static void HordeHealthTouch(Ent self, Ent toucher)
    {
        if (!CanTouchItem(self, toucher) || self.Healamount == 0f) return;
        bool mega = self.Healtype == 2f;
        if (mega && toucher.Health >= 250f || !THeal(toucher, self.Healamount, mega)) return;
        PlaySound(toucher, ChTriggerSingle, self.Noise, 1, AttnNorm);
        if (self.Owner) self.Owner.Wait = 0f;
        Delete(self);
    }

    internal static void DropBackpack(Ent self)
    {
        if (!self.Charmed) Backpack.Drop(self.Host);
    }

    // ---- shots ------------------------------------------------------------------------------------------------------------

    internal static void MissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner && toucher) return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != DamageNo)
        {
            float damage = self.Dmg == 0f ? 100f : self.Dmg;
            damage += Random() * damage * 0.2f;
            if (ResistExplosions(toucher)) damage *= 0.5f;
            if (toucher.ResistRockets != 0f)
            {
                damage = ResistDamage(toucher, ItRockets, damage);
                ResistRockets(toucher, self.Origin);
            }
            TDamage(toucher, self, self.Owner, damage, self.Projectiledeathtype);
            if (!self) return;
        }
        self.Enemy = toucher;
        SetTouch(self, null);
        self.Solid = SolidNot;
        SetThink(self, MissileExplode);
        self.Nextthink = Time;
    }

    private static void MissileExplode(Ent self)
    {
        float damage = self.Dmg == 0f ? 100f : self.Dmg;
        TRadiusDamage(self, self.Owner, damage * 1.2f, self.Projectiledeathtype, self.Enemy);
        SetOrigin(self, self.Origin - 8f * Normalize(self.Velocity));
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void MultiGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner && toucher) return;
        if (toucher.Takedamage == DamageAim)
        {
            MiniGrenadeExplode(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "weapons/bounce.wav", 1, AttnNorm);
        if (self.Velocity == Vector3.Zero) self.Avelocity = Vector3.Zero;
    }

    internal static void MultiGrenadeExplode(Ent self)
    {
        for (int i = 0; i < 5; i++) MiniGrenadeLaunch(self, i * 72f);
        Delete(self);
    }

    private static void MiniGrenadeLaunch(Ent self, float turn)
    {
        Ent missile = SpawnEntity("MiniGrenade");
        missile.Flags = FlProjectile;
        missile.Owner = self.Owner;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = self.Projectiledeathtype;
        missile.Clipgroup = self.Clipgroup;
        MakeVectors(self.Angles with { X = 0f, Y = self.Angles.Y + turn });
        missile.Velocity = v_forward * 100f + v_up * 400f + v_forward * (Crandom() * 60f - 30f) + v_right * (Crandom() * 40f - 20f) + v_up * (Crandom() * 60f - 30f);
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        SetModel(missile, "progs/mervup.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin);
        SetTouch(missile, MultiGrenadeTouch);
        SetThink(missile, MiniGrenadeExplode);
        missile.Nextthink = Time + 1f + Crandom() * 0.5f;
        Push(Lists.Projectiles, missile);
    }

    private static void MiniGrenadeExplode(Ent self)
    {
        TRadiusDamage(self, self.Owner, IsPlayer(self.Owner) ? 90f : 60f, self.Projectiledeathtype, World);
        TeExplosion2(self.Origin, 230, 5);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3.wav", 1, AttnNorm);
        BecomeExplosion(self);
    }

    internal static void BionicExplode(Ent self)
    {
        TRadiusDamage(self, self.Owner, 65f, self.Projectiledeathtype, World);
        TeExplosion2(self.Origin, 100, 12);
        PlaySound(self, ChWeaponSingle, "weapons/resist_rocket.wav", 1, AttnNorm);
        Delete(self);
    }

    // ---- proximity bombs --------------------------------------------------------------------------------------------------

    private const float ProximityRange = 140f, ProximityDamage = 95f;
    private const int ProximityMost = 15;

    internal static void ProximityGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self || toucher.Classname == self.Classname) return;
        SetMovetype(self, MovetypeToss);
        if (self.State == 1f) return;
        if (toucher.Velocity != Vector3.Zero || toucher.Takedamage == DamageAim)
        {
            ProximityGrenadeExplode(self, World, World, "");
            self.Think?.Invoke(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "weapons/bounce.wav", 1, AttnNorm);
        SetMovetype(self, MovetypeNone);
        SetSize(self, V(-8, -8, -8), V(8, 8, 8));
        self.State = 1f;
        self.Buddy = toucher;
    }

    /// <summary>Lies there until somebody comes near who is not its owner.</summary>
    internal static void ProximityBomb(Ent self)
    {
        Ent maker = self.Lastvictim;
        if (Time > self.Delay || maker.NumProximityGrenades > ProximityMost || self.Buddy && self.Buddy.Velocity != Vector3.Zero)
        {
            ProximityGrenadeExplode(self, World, World, "");
            self.Think?.Invoke(self);
            return;
        }
        self.Owner = World;
        self.Takedamage = DamageYes;
        foreach (Ent head in InRadius(self.Origin, ProximityRange))
        {
            if (!head || head == self || head.Health <= 0f) continue;
            bool living = (IsPlayer(head) || IsMonster(head)) && head != maker && head.Classname != maker.Classname;
            bool bomb = head.Classname == self.Classname && head.State == 0f && head.Lastvictim != maker;
            if (!living && !bomb) continue;
            TraceLine(self.Origin, head.Origin, MoveNomonsters, self);
            if (trace_fraction != 1f) continue;
            PlaySound(self, ChWeaponSingle, "hipweap/proxwarn.wav", 1, AttnNorm);
            ProximityGrenadeExplode(self, World, World, "");
            self.Nextthink = Time + 0.5f;
            return;
        }
        self.Nextthink = Time + 0.25f;
    }

    internal static void ProximityGrenadeExplode(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.State == 2f) return;
        self.Takedamage = DamageNo;
        self.Lastvictim.NumProximityGrenades -= 1f;
        self.State = 2f;
        self.Owner = self.Lastvictim;
        SetThink(self, ProximityExplode);
        self.Nextthink = Time + 0.1f;
    }

    private static void ProximityExplode(Ent self)
    {
        string cause = self.Projectiledeathtype.Length != 0 ? self.Projectiledeathtype : DeathType.Of(QuakeWeaponId.ProximityGun);
        TRadiusDamage(self, self.Owner, ProximityDamage, cause, World);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3.wav", 1, AttnNorm);
        BecomeExplosion(self);
    }

    // ---- beams ------------------------------------------------------------------------------------------------------------

    private const float ShadowbeamRange = 1225f;

    /// <summary>A beam that goes through everybody and bounces off walls; it loses a tenth of its damage with every hit.</summary>
    internal static void ShadowbeamFire(Ent self, Vector3 org, Vector3 dir, float damage, string deathtype)
    {
        PlaySound(self, ChWeaponSingle, "weapons/shadowbeam_fire.wav", 1, AttnNorm);
        float left = ShadowbeamRange;
        List<(Ent Who, Vector3 Where)> hits = [];
        for (int bounce = 0; bounce < 64 && left > 0f; bounce++)
        {
            TraceLine(org, org + dir * left, MoveWorldonly, self);
            Vector3 end = trace_endpos, normal = trace_plane_normal;
            bool stop = trace_fraction >= 1f || PointContents(end) == ContentSky;
            float length = VLen(end - org);
            foreach (Ent e in InRadius((org + end) * 0.5f, length * 0.5f + 64f))
            {
                if (!e || e == self || e.Takedamage == DamageNo || hits.Exists(hit => hit.Who == e)) continue;
                Vector3 near = org + dir * Bound(0f, Dot((e.Absmin + e.Absmax) * 0.5f - org, dir), length);
                if (near == Vector3.Clamp(near, e.Absmin, e.Absmax)) hits.Add((e, near));
            }
            Game.Beam(SmbParticleKind.Beam, org, end, duration: 0.3f);
            if (stop) break;
            left -= length;
            org = end + normal;
            dir = Normalize(dir - 2f * Dot(dir, normal) * normal);
        }
        foreach ((Ent who, Vector3 where) in hits)
        {
            if (!who || damage <= 0f) continue;
            SpawnBlood(where, V(0, 0, 100), damage, who);
            TDamage(who, self, self, damage, deathtype);
            damage = Floor(damage * 0.9f);
        }
    }

    /// <summary>The nearest one in sight that a shot may fly after.</summary>
    internal static Ent WPickNearbyTarget(Ent self, Ent attacker, float range, bool infront, bool any)
    {
        bool zombies = (WeaponFlags(DeathWeaponOf(self.Projectiledeathtype)) & WeaponBit.Hitundead) != 0;
        Ent best = World;
        float nearest = float.MaxValue;
        foreach (Ent e in InRadius(self.Origin, range))
        {
            if ((e.Flags & FlNotarget) != 0 || e.Takedamage == DamageNo || e == attacker || e == self || e.Charmed || !DamageValidTarget(e, attacker)) continue;
            if (!IsPlayer(e) && !IsMonster(e) && e.Classname != "monster_hitbox" && !(any && e.Classname != "door")) continue;
            if (e.Clipgroup is { } group && Equals(group, self.Clipgroup)) continue;
            if ((e.Monsterdef.Spawnflags & MonsterBit.Undead) != 0 && !zombies) continue;
            Vector3 center = (e.Absmin + e.Absmax) * 0.5f, way = center - self.Origin;
            if (way.LengthSquared() >= nearest || infront && Dot(Normalize(way), v_forward) <= 0.66f) continue;
            TraceLine(self.Origin, center, MoveNomonsters, self);
            if (trace_inopen && trace_inwater || trace_fraction != 1f && trace_ent != e) continue;
            best = e;
            nearest = way.LengthSquared();
        }
        return best;
    }
}
