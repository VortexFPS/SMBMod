#nullable disable warnings
using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters;

/// <summary>Who hurts whom (<c>server/combat.qc</c>), on top of the weapons' own <see cref="Qc.Damage"/>.</summary>
internal static partial class MonsterRuntime
{
    private const float AggroMin = 5f, AggroAdd = 2f;
    private const float BossReductionMax = 0.8f, SplitTeleportRange = 512f;

    /// <summary>Raised when a monster dies for good: the monster, who killed it, and how.</summary>
    internal static event Action<Entity, Entity?, string>? MonsterDied;

    private static bool _insideRadius;

    internal static void ForgetDeathListeners() => MonsterDied = null;

    // ---- causes -------------------------------------------------------------------------------------------------------

    /// <summary>Whether the map killed it, or nothing in particular did.</summary>
    internal static bool IsWorldDeath(string deathtype)
        => DeathIs(deathtype, DeathType.Void) || DeathIs(deathtype, DeathType.Hurttrigger) || DeathIs(deathtype, DeathType.Kill)
            || DeathIs(deathtype, DeathType.Generic) || DeathIs(deathtype, DeathType.Lava) || DeathIs(deathtype, DeathType.Checkpoint);

    internal static bool DeathIs(string deathtype, string cause)
    {
        string kind = DeathTypes.BaseOf(deathtype);
        return kind == DeathTypes.BaseOf(cause) || kind == "swallow" && cause == DeathType.Swallow;
    }

    internal static bool DeathIsWeapon(string deathtype, QuakeWeaponId weapon) => Qc.WeaponOf(deathtype) == weapon;
    internal static QuakeWeaponId DeathWeaponOf(string deathtype) => Qc.WeaponOf(deathtype);

    // ---- whom can it hurt ---------------------------------------------------------------------------------------------

    /// <summary>No player hurts another in cooperative play, and charmed monsters are friends of their owner's friends.</summary>
    internal static bool DamageValidTarget(Ent targ, Ent attacker)
    {
        if (targ.Classname == "monster_hitbox") targ = targ.Realowner;
        if (attacker.Classname == "monster_hitbox") attacker = attacker.Realowner;
        if (!attacker || targ == attacker) return true;
        if (Coop && !SmbRules.Dodgeball && IsPlayer(targ) && IsPlayer(attacker)) return false;
        if ((targ.Monsterdef.Spawnflags & MonsterBit.Decoy) != 0) return false;
        if (targ.Charmed && !targ.Charmer) return false;
        if (IsMonster(targ) && targ.Charmed)
            return targ.Charmer != attacker && targ.Charmer != attacker.Charmer && !(Coop && IsPlayer(targ.Charmer));
        if (IsMonster(attacker) && attacker.Charmed)
            return attacker.Charmer != targ && (!targ.Charmer || attacker.Charmer != targ.Charmer)
                && !(Coop && IsPlayer(attacker.Charmer) && (IsPlayer(targ) || IsPlayer(targ.Charmer)));
        return true;
    }

    /// <summary>Whether a blast at the inflictor reaches the target.</summary>
    internal static bool CanDamage(Ent targ, Ent inflictor)
    {
        if (targ.Takedamage == DamageNo) return false;
        Vector3 from = (inflictor.Absmin + inflictor.Absmax) * 0.5f, to = (targ.Absmin + targ.Absmax) * 0.5f;
        TraceLine(from, to, MoveNomonsters, inflictor);
        if (trace_fraction == 1f) return true;
        if (targ.MoveMovetype == MovetypePush || targ.Solid == SolidBsp) return trace_ent == targ;
        foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[new(15f, 15f, 0f), new(-15f, -15f, 0f), new(-15f, 15f, 0f), new(15f, -15f, 0f)])
        {
            TraceLine(from, to + corner, MoveNomonsters, inflictor);
            if (trace_fraction == 1f) return true;
        }
        return false;
    }

    // ---- dealing damage -----------------------------------------------------------------------------------------------

    /// <summary>
    /// Hurts somebody. The rules for players (powerups, armor) are those of the rest of the mod; what happens to monsters
    /// and other things that take damage is in <see cref="Hurt"/>.
    /// </summary>
    internal static void TDamage(Ent targ, Ent inflictor, Ent attacker, float damage, string deathtype)
    {
        if (!targ || targ.Takedamage == DamageNo || damage <= 0f) return;
        Entity? by = attacker.HostOrNull;
        if (by is not null && !Qc.IsPlayer(by) && !QuakeDamageRules.Handles(deathtype))
            damage *= StatusEffectManager.Modifiers(by).DamageDealt * by.Smb().DamageMod;
        float dealt = Qc.Damage(targ.Host, inflictor.HostOrNull, by, damage, deathtype);
        if (dealt <= 0f || !targ || !IsPlayer(targ) || targ.Health <= 0f) return;
        if (IsMonster(attacker) && attacker.Poisonous || inflictor && inflictor.Poisonous) Lengthen(QuakeStatusEffectId.Poisoned, targ);
        if (Deathmatch == 0f && targ != attacker && (IsMonster(attacker) && attacker.Confusing || inflictor && inflictor.Confusing))
            Lengthen(QuakeStatusEffectId.Confused, targ);
    }

    private static void Lengthen(QuakeStatusEffectId effect, Ent targ)
    {
        float until = Time + Floor(Skill + 3f + 2f * Random());
        if (until > StatusTime(effect, targ)) StatusApply(effect, targ, until, 0f);
    }

    /// <summary>Everything that takes damage through the monster scripts gets <see cref="OnHurt"/>, unless the engine or a trigger handles it.</summary>
    internal static void ListenForDamage(Entity e)
    {
        if (e.GtEventDamage is null && !Qc.IsPlayer(e)) MapMover.InstallEventDamage(e, OnHurt);
    }

    private static void OnHurt(Entity self, Entity? inflictor, Entity? attacker, string deathtype, float damage, Vector3 hitLoc, Vector3 force)
    {
        Ent targ = Ent.Of(self);
        if (!targ || targ.Takedamage == DamageNo || damage <= 0f) return;
        if (targ.Classname != "monster_hitbox")
        {
            Hurt(targ, targ, Ent.Of(inflictor), Ent.Of(attacker), damage, deathtype);
            return;
        }
        // A hitbox is a piece of its owner.
        Ent owner = targ.Owner;
        if (!owner || owner.Takedamage == DamageNo) return;
        bool alive = owner.Health > 0f;
        Hurt(owner, targ, Ent.Of(inflictor), Ent.Of(attacker), damage, deathtype);
        if (alive && owner.Health <= 0f) QuakeDamageRules.OnKilled(owner.Host, attacker, deathtype);
    }

    /// <summary>The part of <c>T_Damage</c> after the attacker's side is settled.</summary>
    private static void Hurt(Ent targ, Ent orig, Ent inflictor, Ent attacker, float damage, string deathtype)
    {
        SmbState state = targ.Host.Smb();
        bool showpain = true, handled = QuakeDamageRules.Handles(deathtype);
        if (AiImmunebreakable(attacker, targ)) return;
        if (targ.IsFrozen)
        {
            if ((targ.Monsterdef.Spawnflags & MonsterBit.Boss) != 0) return;
            showpain = false;
        }
        if (!DamageValidTarget(targ, attacker)) return;

        // More players make a boss tougher; never by all of it.
        if ((targ.Monsterdef.Spawnflags & MonsterBit.Boss) != 0) damage -= damage * Min(PlayerScale / PlayerScaleMax, BossReductionMax);
        float push = damage;
        // The breeze pushes much harder than it hurts.
        if (DeathIs(deathtype, DeathType.Breeze)) damage *= 0.05f;
        if (!handled || orig != targ) damage *= StatusEffectManager.Modifiers(targ.Host).DamageTaken;
        if (targ.Classname == "block" && !IsPlayer(attacker)) damage = 1f;

        float armor = targ.Armorvalue > 0f ? QuakeItems.ArmorStrength(state.Armor) : 0f;
        bool magic = DeathTypes.HasHitType(deathtype, QuakeDamageRules.Magic) || QuakeWeapons.Get(Qc.WeaponOf(deathtype)).Has(QuakeWeaponFlags.Mana);
        if (magic && state.Armor == QuakeArmor.Mage) armor *= 1.5f;
        if (DeathTypes.HasHitType(deathtype, DeathTypes.ArmorPierce)) armor *= 0.5f;
        if (attacker) armor *= 1f - StatusEffectManager.Modifiers(attacker.Host).ArmorIgnored;
        if (DeathTypes.BaseOf(deathtype) is DeathTypes.Drown or DeathTypes.Generic or QuakeDamageRules.Prefix + "poisoned" or QuakeDamageRules.Prefix + "burning")
            armor = 0f;
        float save = Ceil(armor * damage), take = Ceil(damage - save);

        if (Time - targ.DmgTime > 1f)
        {
            targ.DmgTake = 0f;
            targ.DmgTime = Time;
        }
        targ.DmgTake += take;

        if (inflictor && (targ.MoveMovetype == MovetypeWalk || targ.MoveMovetype == MovetypeStep && inflictor == attacker
            && DeathIsWeapon(deathtype, QuakeWeaponId.Tuba) && (targ.Monsterdef.Spawnflags & MonsterBit.Stationary) == 0))
        {
            targ.Velocity += Normalize(targ.Origin - (inflictor.Absmin + inflictor.Absmax) * 0.5f) * (Max(damage, push) * 8f) + V(0, 0, 1);
            UnsetOnGround(targ);
        }

        if ((targ.Flags & FlGodmode) != 0 || !handled && damage < 666f && StatusActive(QuakeStatusEffectId.Invulnerability, targ)) return;
        // The one Chthon that weapons can kill does not like lightning.
        if (targ.Monsterdef == Monsters.Chthon && (targ.Spawnflags & 2) != 0 && DeathIsWeapon(deathtype, QuakeWeaponId.Lightning)) take *= 2f;

        targ.Health -= take;
        if (save > 0f)
        {
            targ.Armorvalue = Max(targ.Armorvalue - save, 0f);
            if (save >= targ.Armorvalue && state.Armor != QuakeArmor.Tech) state.Armor = QuakeArmor.None;
        }
        if (targ.Health <= 0f)
        {
            Killed(targ, inflictor, attacker, deathtype);
            return;
        }

        bool monster = IsMonster(targ);
        if (monster && targ != attacker && damage > 0f && (IsMonster(attacker) && attacker.Confusing || inflictor && inflictor.Confusing))
            Lengthen(QuakeStatusEffectId.Confused, targ);
        if (monster && attacker && !targ.IsFrozen && (targ.Spawnflags & SpawnAltTarg) != 0 && IsQBJMap()) FireOnReact(targ, attacker);

        bool trap = DeathIs(deathtype, DeathType.Trap) && !(IsTurret(attacker) && !targ.Movetarget);
        if (monster && attacker && !trap && (targ.Monsterdef.Spawnflags & (MonsterBit.Noaggro | MonsterBit.Notarget | MonsterBit.Undead)) == 0)
        {
            CallPets(targ, attacker);
            GetMad(targ, attacker);
        }

        if ((targ.Monsterdef.Spawnflags & MonsterBit.Multipart) != 0 && targ != orig && orig.ThPain is not null)
            orig.StartPain(attacker, take, deathtype);
        else if (targ.ThPain is not null && showpain)
        {
            targ.StartPain(attacker, take, deathtype);
            // On nightmare monsters seldom stop because of pain.
            if (Skill == 3f && monster) targ.PainFinished = Time + 5f;
        }
    }

    /// <summary>In some maps a monster fires targets when it is hurt: the first by a shooter, the third at half its health.</summary>
    private static void FireOnReact(Ent targ, Ent attacker)
    {
        int skip = Bit(1) | Bit(3) | Bit(4);
        if (IsPlayer(attacker) || IsMonster(attacker)) skip &= ~Bit(1);
        if (targ.Health <= Floor(targ.MaxHealth * 0.5f)) skip &= ~Bit(3);
        SubUseTargetsEx(targ, attacker, World, skip, false);
        if ((skip & Bit(1)) == 0) targ.Target = "";
        targ.Target2 = "";
        if ((skip & Bit(3)) == 0) targ.Target3 = "";
    }

    /// <summary>The attacker's charmed monsters join in.</summary>
    private static void CallPets(Ent targ, Ent attacker)
    {
        foreach (Ent pet in MonsterEnts())
        {
            if (pet.Charmer != attacker || !pet.Charmed || pet.IsFrozen || pet.Health <= 0f || pet.Enemy == targ || !MayReaggro(pet)) continue;
            if (CanTeleportToTarget(pet, targ, SplitTeleportRange)) TeleportToTarget(pet, targ, true);
            if (IsPlayer(pet.Enemy)) pet.Oldenemy = pet.Enemy;
            pet.Enemy = targ;
            pet.AggroTime = Time;
            FoundTarget(pet);
        }
    }

    private static bool MayReaggro(Ent monster) => monster.AggroTime == 0f || monster.AggroTime + AggroMin + Random() * AggroAdd < Time;

    /// <summary>A monster turns on whoever hurt it, unless that is one of its own kind.</summary>
    private static void GetMad(Ent targ, Ent attacker)
    {
        if (targ == attacker || attacker == targ.Enemy || targ.Charmer == attacker || targ.Charmed || targ.IsFrozen) return;
        if (targ.Classname == attacker.Classname && (targ.Monsterdef.Spawnflags & MonsterBit.Infight) == 0) return;
        if ((Coop || GameType == GametypeHorde) && IsPlayer(targ.Enemy) && IsPlayer(attacker))
        {
            if (!MayReaggro(targ)) return;
            targ.AggroTime = Time;
        }
        if (IsPlayer(targ.Enemy)) targ.Oldenemy = targ.Enemy;
        targ.Enemy = attacker;
        FoundTarget(targ);
    }

    /// <summary>An explosion: full damage in the middle, half a point less for every unit.</summary>
    internal static void TRadiusDamage(Ent inflictor, Ent attacker, float damage, string deathtype, Ent ignore)
    {
        if (_insideRadius) return;
        _insideRadius = true;
        try
        {
            Vector3 center = (inflictor.Absmin + inflictor.Absmax) * 0.5f;
            string splash = DeathTypes.IsSpecial(deathtype) ? deathtype : DeathTypes.WithHitType(deathtype, DeathTypes.Splash);
            foreach (Ent head in InRadius(center, damage + 40f))
            {
                if (!head || head == ignore || AiImmunebreakable(attacker, head)) continue;
                if (AiFoundbreakable(attacker, head, true) && head.Brktrigmissile != 0)
                {
                    head.Use?.Invoke(head, attacker, inflictor);
                    continue;
                }
                if (head.Takedamage == DamageNo) continue;
                object? group = head.Clipgroup;
                if (attacker != head && group is not null && (Equals(group, inflictor.Clipgroup) || Equals(group, attacker.Clipgroup))) continue;
                float points = damage - 0.5f * VLen(center - (head.Absmin + head.Absmax) * 0.5f);
                if (head == attacker || !DeathIsWeapon(deathtype, QuakeWeaponId.Bfg) && ResistExplosions(head)) points *= 0.5f;
                // Zombies always go to pieces.
                if ((head.Monsterdef.Spawnflags & MonsterBit.Undead) != 0 && points > head.Health * 0.25f) points = 120f;
                if (DeathIs(deathtype, DeathType.Discharge) && !Qc.InLiquid(head.Origin)) points = 0f;
                if (points > 0f && CanDamage(head, inflictor)) TDamage(head, inflictor, attacker, points, splash);
            }
        }
        finally
        {
            _insideRadius = false;
        }
    }

    internal static bool THeal(Ent e, float amount, bool ignoreMax) => Qc.Heal(e.Host, amount, ignoreMax);

    /// <summary>Lightning that something throws back: a bolt or a ball of plasma in some direction.</summary>
    internal static void LightningReflection(Vector3 start, Ent source, float damage, string deathtype)
    {
        TraceLine(start, start + RandomVec() * 1000f, MoveNormal, source);
        Vector3 end = trace_endpos;
        if (Random() < 0.5f)
        {
            Ent missile = LaunchPlasma(source, start, Normalize(end - start));
            missile.Projectiledeathtype = deathtype;
            CsqcProjectile(missile, true, QuakeProjectileId.Plasma, true);
            return;
        }
        SendCSQCLightningBeam(start, end);
        LightningDamage(start, end, World, damage, deathtype);
    }

    // ---- odd ways to go -----------------------------------------------------------------------------------------------

    private static void Discharge(Ent self)
        => PlaySound(self, ChWeaponSingle, $"weapons/light2/lgdis{1 + Qc.RandomInt(3)}.wav", 1, AttnNorm);

    /// <summary>Struck by lightning: flickers for a moment and is gone.</summary>
    internal static void ZappyDeath(Ent self)
    {
        SetThink(self, Gibhim);
        self.Nextthink = Time;
    }

    internal static void Gibhim(Ent self)
    {
        self.Elec = !self.Elec;
        self.Effects = self.Elec ? EfMuzzleflash : EfDimlight;
        if (self.Elec)
        {
            Discharge(self);
            Particle(self.Origin, Vector3.Zero, 244, 10);
        }
        self.Exptime += 0.1f;
        SetThink(self, Gibhim);
        self.Nextthink = Time + 0.1f;
        if (self.Exptime < 1.6f) return;
        self.Effects &= ~(EfDimlight | EfMuzzleflash);
        for (int i = 0; i < 3; i++)
        {
            TraceLine(self.Origin, self.Origin + RandomVec() * 120f, MoveNomonsters, self);
            SendCSQCLightningBeam(self.Origin, trace_endpos);
        }
        Discharge(self);
        self.Exptime = 0f;
        SetThink(self, SubVanishOrRemove);
        self.Nextthink = Time;
    }

    /// <summary>Eaten by the Star: shrinks away.</summary>
    internal static void Swallow(Ent self)
    {
        if (self.Scale == 0f) self.Scale = 1f;
        self.SwallowTime = Time;
        SetThink(self, SwallowThink);
        self.Nextthink = Time;
    }

    private static void SwallowThink(Ent self)
    {
        float left = (self.Scale == 0f ? 1f : self.Scale) - FrameTime * 2f;
        if (left <= 0.01f || Time > self.SwallowTime + 5f)
        {
            SubVanishOrRemove(self);
            return;
        }
        self.Scale = left;
        self.Nextthink = Time;
    }

    internal static void HappyDeath(Ent self)
    {
        PlaySoundAt(World, self.Origin, ChPain, "misc/cheer.wav", 1, AttenNorm);
        SendEffect(QuakeEffectId.Cheer, self.Origin, Vector3.Zero, 1);
    }

    internal static void SimpleGib(Ent self)
    {
        PlaySoundAt(World, self.Origin, ChVoice, "player/udeath.wav", 1, AttenNorm);
        SendEffect(QuakeEffectId.Gib, self.Origin, Vector3.Zero, 1);
    }

    // ---- targets ------------------------------------------------------------------------------------------------------

    internal static void SubUseTargets(Ent self, Ent actor, Ent trigger) => SubUseTargetsEx(self, actor, trigger, 0, false);

    /// <summary>Fires what the entity points at. <paramref name="skip"/> has a bit (1 to 4) for every target that stays quiet.</summary>
    internal static void SubUseTargetsEx(Ent self, Ent actor, Ent trigger, int skip, bool nomessage)
    {
        string[] targets = [Kept(1, self.Target), Kept(2, self.Target2), Kept(3, self.Target3), Kept(4, self.Target4)];
        string message = nomessage ? "" : self.Message, noise = self.Noise, killtarget = self.Killtarget;
        bool one = self.TargetRandom;
        if (self.Delay != 0f && Triggers is not null) Triggers.After(self.Delay, Now);
        else Now();

        string Kept(int slot, string name) => (skip & Bit(slot)) != 0 ? "" : name;

        void Now()
        {
            if (message.Length != 0 && IsPlayer(actor))
            {
                CenterPrint(actor, message);
                PlaySound(actor, ChanAuto, noise.Length == 0 ? QuakeTriggerWorld.TalkSound : noise, 1, AttnNorm);
            }
            foreach (Ent victim in Named(killtarget))
            {
                if (Triggers is not null) Triggers.RemoveEntity(victim.Host);
                else Delete(victim);
            }
            List<Ent> choices = [];
            foreach (string target in targets)
            {
                foreach (Ent t in Named(target))
                {
                    if (!t || t == self || t.Use is null) continue;
                    if (one) choices.Add(t);
                    else t.Use(t, actor, self);
                }
            }
            if (choices.Count == 0) return;
            Ent chosen = choices[Qc.RandomInt(choices.Count)];
            chosen.Use?.Invoke(chosen, actor, self);
        }
    }
}
