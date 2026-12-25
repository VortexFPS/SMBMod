using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Champions;

/// <summary>A player and the champion they play: what is chosen, what form it has now, and what its ability is doing.</summary>
public sealed class ChampionPlayer
{
    private readonly List<(float Time, Action Step)> _later = [];
    private readonly Dictionary<Entity, float> _bumped = [];
    private Saved? _saved;

    private sealed record Saved(float Health, float Armor, QuakeArmorType ArmorType, QuakeWeaponId[] Owned, QuakeWeaponId[] Dual, QuakeWeaponId Selected);

    internal ChampionPlayer(QuakeChampionsModule module, Player player, QuakePlayerState state)
    {
        Module = module;
        Player = player;
        State = state;
    }

    public QuakeChampionsModule Module { get; }
    public Player Player { get; }
    public QuakePlayerState State { get; }
    public SmbState Smb => Player.Smb();

    /// <summary>What the player asked for. The rules may still give someone else.</summary>
    public QuakeChampionId Chosen { get; internal set; } = QuakeChampionId.Ranger;

    /// <summary>The champion being played, without the form it may have changed into.</summary>
    public QuakeChampionId Base { get; internal set; }

    /// <summary>The form the champion has changed into, or <see cref="QuakeChampionId.None"/>.</summary>
    public QuakeChampionId Form { get; private set; }

    /// <summary>When the form ends by itself; 0 means it does not.</summary>
    public float FormUntil { get; private set; }
    public QuakeChampionId Id => Form != QuakeChampionId.None ? Form : Base;
    public QuakeChampionDef Def => QuakeChampions.Get(Id);
    public ChampionBehavior Behavior => ChampionBehavior.Of(Id);
    public float Now => Qc.Time;

    /// <summary>The form has no health of its own: hurting it hurts the champion.</summary>
    public bool SharesHealth { get; private set; }

    /// <summary>How far the corruption of a Dryad has gone, 0 to 10. Kept while they change back and forth.</summary>
    public float Corruption { get; set; }

    // ---- ability -----------------------------------------------------------------------------------------------------

    public float AbilityTime { get; set; }
    public float AbilityMax { get; set; }
    public float ActiveUntil { get; set; }
    public float PassiveTime { get; set; }
    public float PassiveMax { get; set; }

    /// <summary>The ability button is down this frame.</summary>
    public bool AbilityHeld { get; internal set; }

    /// <summary>A press that came as a message counts as held for this long.</summary>
    internal float PulseUntil { get; set; }

    /// <summary>Bought from the shop: shorter waits for the ability, more health.</summary>
    public int CooldownUpgrades { get; set; }
    public int HealthUpgrades { get; set; }

    /// <summary>Starts the wait before the ability can be used again.</summary>
    public void Cooldown(float seconds)
    {
        AbilityMax = seconds * MathF.Pow(0.8f, CooldownUpgrades);
        AbilityTime = Now + AbilityMax;
    }

    public void PassiveCooldown(float seconds) => (PassiveMax, PassiveTime) = (seconds, Now + seconds);

    // ---- free for the behavior; cleared when the champion or form changes ------------------------------------------------

    public float Time1, Time2, Time3, Fuel, Charge;
    public int Count, Jumps;
    public bool Flag;
    public Vector3 Heading;
    public Entity? Linked;
    public List<Entity> Things { get; } = [];

    /// <summary>Monsters on this player's side because of the ability.</summary>
    public List<Entity> Allies { get; } = [];

    // ---- movement --------------------------------------------------------------------------------------------------------

    internal bool JumpSeen, JumpHeld;

    /// <summary>Velocity before this frame's collisions, for telling what a bump was like.</summary>
    internal Vector3 LastVelocity;
    internal float LastArmor;
    public bool Firing => Player.WeaponState(new WeaponSlot(0)).ButtonAttack;
    public bool Firing2 => Player.ButtonAttack2;
    public bool JumpDown => State.JumpPressed;
    public bool OnGround => QuakeGame.OnGround(Player);
    public Vector3 Flat => Player.Velocity with { Z = 0f };
    public float MaxSpeed => (Api.Cvars.GetFloat("sv_maxspeed") is > 0f and var speed ? speed : 320f) * Def.SpeedScale;
    public Axes Facing => Axes.From(new Vector3(0f, Qc.ViewAngles(Player).Y, 0f));

    /// <summary>The direction of the movement keys, or straight ahead when none is down.</summary>
    public Vector3 WishDirection
    {
        get
        {
            Axes f = Facing;
            Vector3 wish = f.F * Player.MovementForward + f.R * Player.MovementRight;
            return wish.LengthSquared() < 1f ? f.F : Vector3.Normalize(wish);
        }
    }

    // ---- helpers -----------------------------------------------------------------------------------------------------------

    public float Health
    {
        get => Player.GetResource(ResourceType.Health);
        set => Player.SetResource(ResourceType.Health, value);
    }

    /// <summary>Runs a step later. Dropped if the player dies or becomes someone else first.</summary>
    public void After(float delay, Action step) => _later.Add((Now + delay, step));

    public void Voice(string sample) => Qc.Sound(Player, SoundChannel.Voice, sample);

    public void Say(string pattern, int count) => Voice(Qc.Pick(pattern, count));

    /// <summary>True once per <paramref name="wait"/> seconds for each target.</summary>
    public bool MayBump(Entity target, float wait)
    {
        if (_bumped.TryGetValue(target, out float next) && Now < next) return false;
        _bumped[target] = Now + wait;
        return true;
    }

    internal void RunSteps()
    {
        for (int i = 0; i < _later.Count;)
        {
            if (_later[i].Time > Now + 0.0001f) { i++; continue; }
            Action step = _later[i].Step;
            _later.RemoveAt(i);
            step();
        }
    }

    internal void ClearWork()
    {
        _later.Clear();
        _bumped.Clear();
        foreach (Entity thing in Things)
            if (!thing.IsFreed) Qc.Remove(thing);
        Things.Clear();
        Linked = null;
        Time1 = Time2 = Time3 = Charge = 0f;
        Fuel = 100f;
        Count = Jumps = 0;
        Flag = false;
        Heading = Vector3.Zero;
        ActiveUntil = PassiveTime = PassiveMax = 0f;
    }

    // ---- forms ---------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Changes into another form with health of its own. The old body, its armor and its weapons come back when the form ends,
    /// whether by time or because the form is killed. With no <paramref name="health"/> the form shares the health and armor.
    /// </summary>
    public void Transform(QuakeChampionId form, float seconds, float health)
    {
        if (_saved is null)
        {
            SmbState s = Smb;
            _saved = new Saved(Health, Player.GetResource(ResourceType.Armor), State.ArmorType, [.. s.Owned], [.. s.Dual], s.Selected);
        }
        Behavior.Clear(this);
        ClearWork();
        Form = form;
        SharesHealth = health <= 0f;
        FormUntil = seconds > 0f ? Now + seconds : 0f;
        Module.Dress(this);
        if (health > 0f) Health = health;
        AbilityMax = 1f;
        AbilityTime = Now + 1f;
        Effect();
        Behavior.Activate(this);
    }

    /// <summary>Back to the champion itself.</summary>
    public void EndForm(bool restore = true)
    {
        if (Form == QuakeChampionId.None) return;
        Behavior.Clear(this);
        ClearWork();
        Form = QuakeChampionId.None;
        FormUntil = 0f;
        if (restore && _saved is { } saved)
        {
            SmbState s = Smb;
            foreach (QuakeWeaponId id in s.Owned.ToArray())
                if (!saved.Owned.Contains(id)) QuakeWeaponRegistry.Take(Player, id);
            foreach (QuakeWeaponId id in saved.Owned) QuakeWeaponRegistry.Give(Player, id, ammo: false);
            foreach (QuakeWeaponId id in saved.Dual) s.Dual.Add(id);
            QuakeWeaponRegistry.Select(Player, saved.Selected, force: true);
            if (!SharesHealth)
            {
                Health = saved.Health;
                Player.SetResource(ResourceType.Armor, saved.Armor);
                State.ArmorType = saved.ArmorType;
            }
            Effect();
        }
        _saved = null;
        SharesHealth = false;
        Module.Dress(this, giveWeapons: restore);
        QuakeWeaponRegistry.Context(Player, 0).AttackFinished = Now + 1f;
        if (AbilityTime < Now + 2f) Cooldown(2f);
    }

    private void Effect() => ChampionTools.Flash(Player.Origin);
}
