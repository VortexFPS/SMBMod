using System.Numerics;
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
using static SMBMod.Server.Champions.ChampionTools;

namespace SMBMod.Server.Champions;

// Champions who put things into the world that act by themselves.

/// <summary>Allies brought back or called in by a champion. They come from <see cref="Qc.SummonAlly"/>.</summary>
internal static class SummonTools
{
    public const int Most = 10;
    public const float LeftHealth = 20f;

    public static void SetHealth(Entity e, float health)
    {
        e.MaxHealth = MathF.Max(e.MaxHealth, health);
        e.SetResourceExplicit(ResourceType.Health, health);
    }

    /// <summary>Without its champion an ally does not last long.</summary>
    public static void Weaken(Entity ally)
    {
        if (Qc.Health(ally) > LeftHealth) ally.SetResourceExplicit(ResourceType.Health, LeftHealth);
    }

    /// <summary>The oldest one goes when there are too many.</summary>
    public static void Trim(List<Entity> allies)
    {
        allies.RemoveAll(static e => e.IsFreed || !Qc.IsAlive(e));
        if (allies.Count <= Most) return;
        Entity oldest = allies[0];
        allies.RemoveAt(0);
        QuakeGame.Hurt(oldest, null, null, Qc.Health(oldest) + oldest.MaxHealth, QuakeDeathType.Generic);
    }
}

/// <summary>Leaves circle the Dryad and cut whoever comes near. Embracing the corruption is one press away.</summary>
public sealed class DryadBehavior() : ChampionBehavior(QuakeChampionId.Dryad)
{
    public const int MostLeaves = 12;
    private const float LeafDamage = 20f, LeafReach = 12f, SightRadius = 256f;

    public override int Charges(ChampionPlayer c) => (int)c.Corruption;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Corruption >= CorruptedBehavior.Limit) return;
        c.Voice("player_dryad/player_transform.wav");
        c.Corruption = MathF.Min(CorruptedBehavior.Limit, c.Corruption + 1f);
        c.Transform(QuakeChampionId.Corrupted, 0f, 0f);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        c.Corruption = MathF.Max(0f, c.Corruption - dt * 0.5f);
        c.Things.RemoveAll(static e => e.IsFreed);
        if (SmbRules.Deathmatch != 0) return;
        if (c.Now >= c.Time1 && c.Things.Count < MostLeaves)
        {
            c.Time1 = c.Now + 0.5f;
            c.Things.Add(Leaf(c, c.Count++));
        }
    }

    private static Entity Leaf(ChampionPlayer c, int number)
    {
        float phase = number * (MathF.Tau / MostLeaves);
        return Place(c, "leaf", "progs/leaf.mdl", c.Player.Origin, 600f, self =>
        {
            Entity? prey = Foes(c.Player, c.Player.Origin, SightRadius).Where(Qc.IsMonster).OrderBy(e => (e.Origin - self.Origin).LengthSquared()).FirstOrDefault();
            float angle = phase + c.Now * 3f;
            Vector3 home = c.Player.Origin + new Vector3(MathF.Cos(angle) * 48f, MathF.Sin(angle) * 48f, 8f + 12f * MathF.Sin(angle * 2f));
            Vector3 to = (prey is null ? home : Qc.Center(prey)) - self.Origin;
            float step = prey is null ? 40f : 25f;
            Vector3 next = to.Length() <= step ? self.Origin + to : self.Origin + Vector3.Normalize(to) * step;
            Api.Entities.SetOrigin(self, next);
            foreach (Entity it in Foes(c.Player, next, LeafReach + 40f).Where(Qc.IsMonster).ToArray())
            {
                Vector3 near = Vector3.Clamp(next, it.Origin + it.Mins, it.Origin + it.Maxs);
                if ((near - next).Length() > LeafReach || !c.MayBump(it, 0.2f)) continue;
                QuakeGame.Hurt(it, self, c.Player, LeafDamage, QuakeDeathType.Crush);
            }
        }, every: 0.05f);
    }
}

/// <summary>Places blocks to climb on and hide behind. Some hold a surprise.</summary>
public sealed class SteveBehavior() : ChampionBehavior(QuakeChampionId.Steve)
{
    private const float BlockHealth = 5f, BlockTime = 30f, Reach = 100f, Grid = 16f;
    private static readonly string[] Surprises = ["monster_goatling", "monster_creeper", "monster_blocky"];

    public override int Charges(ChampionPlayer c) => c.Things.Count(static e => !e.IsFreed);

    public override float SpeedScale(ChampionPlayer c) => c.OnGround ? 1f : 1f / c.Def.SpeedScale;

    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
        => c.Player.GetResource(ResourceType.Armor) > 0f ? damage * 0.66f : damage;

    public override void Ability(ChampionPlayer c)
    {
        c.Cooldown(c.Def.ActiveCooldown);
        c.Things.RemoveAll(static e => e.IsFreed);
        int limit = Api.Cvars.GetFloat("sv_cheats") > 0f ? 100 : Math.Max(1, ChampionCvars.BlockLimit.Int);
        while (c.Things.Count >= limit)
        {
            Break(c.Things[0]);
            c.Things.RemoveAt(0);
        }
        Vector3 eye = c.Player.Origin + c.Player.ViewOfs;
        TraceResult t = Qc.Trace(eye, eye + Qc.View(c.Player).F * Reach, c.Player);
        if (t.StartSolid) return;
        Vector3 at = t.EndPos - new Vector3(0f, 0f, 16f);
        at = new Vector3(MathF.Round(at.X / Grid), MathF.Round(at.Y / Grid), MathF.Round(at.Z / Grid)) * Grid;
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "player_steve/blockplace.wav");

        Entity block = Qc.Spawn("block", at, c.Player);
        Api.Entities.SetModel(block, "progs/block.mdl");
        Api.Entities.SetSize(block, new Vector3(-16f, -16f, 0f), new Vector3(16f, 16f, 32f));
        block.Solid = Solid.BBox;
        block.TakeDamage = DamageMode.Aim;
        block.Skin = Qc.Random() < 0.2f ? 2 + Qc.RandomInt(2) : Qc.RandomInt(2);
        block.MaxHealth = BlockHealth;
        block.SetResourceExplicit(ResourceType.Health, BlockHealth);
        block.Smb().CanDrag = true;
        block.GtEventDamage = (self, _, _, _, damage, _, _) =>
        {
            float left = Qc.Health(self) - damage;
            self.SetResourceExplicit(ResourceType.Health, left);
            if (left > 0f || self.IsFreed) return;
            bool question = self.Skin == 3;
            Vector3 place = self.Origin + new Vector3(0f, 0f, 24f);
            Break(self);
            if (question) Surprise(c, place);
        };
        Qc.ThinkIn(block, BlockTime, Break);
        c.Module.Track(block);
        c.Things.Add(block);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 0.5f;
        SummonTools.Trim(c.Allies);
    }

    public override void Clear(ChampionPlayer c)
    {
        foreach (Entity ally in c.Allies)
            if (!ally.IsFreed && Qc.IsAlive(ally)) SummonTools.Weaken(ally);
        c.Allies.Clear();
    }

    private static void Surprise(ChampionPlayer c, Vector3 at)
    {
        if (Qc.SummonAlly?.Invoke(Surprises[Qc.RandomInt(Surprises.Length)], at, c.Player) is not { } ally) return;
        ally.Smb().Charmer = c.Player;
        SummonTools.SetHealth(ally, Shop.QuakeChallenges.Active(Shop.QuakeChallenge.OneHealth) ? 1f : MathF.Max(100f, Qc.Health(ally)));
        c.Allies.Add(ally);
    }

    private static void Break(Entity block)
    {
        if (block.IsFreed) return;
        block.TakeDamage = DamageMode.No;
        Qc.SoundAt(block.Origin, "player_steve/blockbreak.wav");
        Qc.Remove(block);
    }
}

/// <summary>
/// Sees a wisp where a monster died and calls it back as a friend. Taken items nearby return early, and the living find each
/// other: everybody respawns next to a living Dusk.
/// </summary>
public sealed class DuskBehavior() : ChampionBehavior(QuakeChampionId.Dusk)
{
    public const string WispClass = "dusk_wisp";
    private const float ReapRadius = 300f, ReapCost = 25f, WispTime = 10f, MostHealth = 200f;

    public override int Charges(ChampionPlayer c) => c.Allies.Count;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Health <= ReapCost) return;
        bool found = false;
        foreach (Entity it in Qc.InRadius(c.Player.Origin, ReapRadius).ToArray())
        {
            if (it.IsFreed) continue;
            if (it.ClassName == WispClass) found |= Raise(c, it);
            else if (it.Smb().Item is { Returning: true } item && item.Def?.Kind is not (QuakeItemKind.Powerup or QuakeItemKind.Health)
                && c.Module.ReapedItems.Add(it))
            {
                it.NextThink = c.Now;
                found = true;
            }
        }
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, found ? "player_dusk/fastfirestart.wav" : "player_dusk/fastfire.wav");
        c.Cooldown(found ? c.Def.ActiveCooldown : 1f);
        if (found) QuakeGame.Hurt(c.Player, c.Player, null, ReapCost, QuakeDeathType.Generic);
    }

    private static bool Raise(ChampionPlayer c, Entity wisp)
    {
        if (Qc.SummonAlly?.Invoke(wisp.Smb().Noise, wisp.Origin, c.Player) is not { } ally) return false;
        ally.Smb().Charmer = c.Player;
        if (Qc.Health(ally) > MostHealth) ally.SetResourceExplicit(ResourceType.Health, MostHealth);
        c.Allies.Add(ally);
        ChampionTools.Flash(wisp.Origin);
        Qc.Remove(wisp);
        return true;
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 0.1f;
        SummonTools.Trim(c.Allies);
    }

    public override void Clear(ChampionPlayer c)
    {
        foreach (Entity ally in c.Allies)
            if (!ally.IsFreed && Qc.IsAlive(ally)) SummonTools.Weaken(ally);
        c.Allies.Clear();
    }

    /// <summary>Marks the place where a monster died. Allies that were called back leave nothing behind.</summary>
    internal static void LeaveWisp(QuakeChampionsModule module, Entity victim)
    {
        if (!Qc.IsMonster(victim) || victim.ClassName.Length == 0 || (victim.Smb().Traits & TargetTraits.Decoy) != 0) return;
        foreach (ChampionPlayer c in module.Players)
            if (c.Allies.Contains(victim)) return;
        if (!module.Players.Any(static c => c.Id == QuakeChampionId.Dusk)) return;
        Entity wisp = Qc.Spawn(WispClass, victim.Origin);
        Api.Entities.SetModel(wisp, "progs/wisp.mdl");
        wisp.Alpha = 0.65f;
        wisp.AVelocity = new Vector3(0f, 45f, 0f);
        wisp.Smb().Noise = victim.ClassName;
        Qc.RemoveAfter(wisp, WispTime);
        module.Track(wisp);
    }

    /// <summary>Puts a player who just spawned next to a living Dusk, when there is room.</summary>
    internal static void JoinDusk(QuakeChampionsModule module, Player player)
    {
        if (SmbRules.Deathmatch != 0 || module.Game.Mode != QuakeGameMode.None || SmbRules.Dodgeball) return;
        foreach (ChampionPlayer dusk in module.Players)
        {
            if (dusk.Id != QuakeChampionId.Dusk || dusk.Player == player || !Qc.IsAlive(dusk.Player)) continue;
            Axes f = dusk.Facing;
            Vector3 org = dusk.Player.Origin, up = new(0f, 0f, 64f);
            ReadOnlySpan<Vector3> offsets =
            [
                up + f.R * 128f - f.F * 64f, up - f.R * 128f - f.F * 64f, up + f.R * 192f, up - f.R * 192f, up + f.R * 64f - f.F * 128f,
                up - f.R * 64f - f.F * 128f,
            ];
            foreach (Vector3 offset in offsets)
            {
                TraceResult side = Api.Trace.Trace(org, player.Mins, player.Maxs, org + offset, MoveFilter.NoMonsters, dusk.Player);
                if (side.StartSolid || side.Fraction < 1f) continue;
                TraceResult down = Api.Trace.Trace(side.EndPos, player.Mins, player.Maxs, side.EndPos - new Vector3(0f, 0f, 400f), MoveFilter.Normal, dusk.Player);
                if (down.StartSolid || down.Fraction >= 1f || Qc.InLiquid(down.EndPos)) continue;
                Api.Entities.SetOrigin(player, down.EndPos + new Vector3(0f, 0f, 1f));
                player.Angles = player.ViewAngles = new Vector3(0f, dusk.Facing.F == Vector3.Zero ? 0f : Qc.ViewAngles(dusk.Player).Y, 0f);
                ChampionTools.Flash(player.Origin);
                return;
            }
        }
    }
}
