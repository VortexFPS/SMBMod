using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Champions;

/// <summary>
/// What makes one champion different, beyond the numbers in <see cref="QuakeChampionDef"/>. One instance serves every player,
/// so everything about a player lives in <see cref="ChampionPlayer"/>.
/// </summary>
public abstract class ChampionBehavior(QuakeChampionId id)
{
    private static readonly Dictionary<QuakeChampionId, ChampionBehavior> ById = CreateAll().ToDictionary(static b => b.Id);

    public QuakeChampionId Id { get; } = id;

    public static IReadOnlyCollection<ChampionBehavior> All => ById.Values;

    public static ChampionBehavior Of(QuakeChampionId id) => ById.TryGetValue(id, out ChampionBehavior? behavior) ? behavior : ById[QuakeChampionId.Ranger];

    private static ChampionBehavior[] CreateAll() =>
    [
        new PlainBehavior(QuakeChampionId.Ranger), new PlainBehavior(QuakeChampionId.Katria), new BanjoBehavior(), new BeanBehavior(),
        new BigJohnBehavior(), new CalebBehavior(), new ChiefBehavior(), new ClippyBehavior(), new CorruptedBehavior(), new CrazyDaveBehavior(),
        new DemonBehavior(), new DingusBehavior(), new DoomBehavior(), new DryadBehavior(), new DuckBehavior(), new DukeBehavior(),
        new DuskBehavior(), new EnyoBehavior(), new ErebusBehavior(), new FloydBehavior(), new GalenaBehavior(), new GoatBehavior(),
        new GordonBehavior(), new GrinchBehavior(), new JesterBehavior(), new KeenBehavior(), new KeylethBehavior(), new KirbyBehavior(),
        new KiwiBehavior(), new MarioBehavior(), new MermaidBehavior(), new MimeBehavior(), new MonkeyBehavior(), new MasterShakeBehavior(),
        new NyxBehavior(), new PapyrusBehavior(), new PepsimanBehavior(), new PoopHeadBehavior(), new ShantaeBehavior(), new SorlagBehavior(),
        new SquireBehavior(), new SteveBehavior(), new V1Behavior(), new ValkyrieBehavior(),
    ];

    /// <summary>The player has just become this champion.</summary>
    public virtual void Activate(ChampionPlayer c) { }

    /// <summary>The player dies, leaves or becomes someone else.</summary>
    public virtual void Clear(ChampionPlayer c) { }

    /// <summary>Every frame of a living player, after movement.</summary>
    public virtual void Think(ChampionPlayer c, float dt) { }

    /// <summary>The ability button went down and the wait is over.</summary>
    public virtual void Ability(ChampionPlayer c) { }

    public virtual float SpeedScale(ChampionPlayer c) => c.Now < c.ActiveUntil ? c.Def.ActiveSpeedScale : 1f;
    public virtual float JumpScale(ChampionPlayer c) => c.Def.JumpScale;

    /// <summary>Before each movement step.</summary>
    public virtual void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args) { }

    /// <summary>Jump is down. <paramref name="fresh"/> is true for the first step of a press.</summary>
    public virtual void Jump(ChampionPlayer c, ref MutatorHooks.PlayerJumpArgs args, bool fresh) { }

    /// <summary>Changes the damage this champion takes.</summary>
    public virtual float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type) => damage;

    /// <summary>Changes the damage this champion deals. <paramref name="weapon"/> is None for anything but a weapon.</summary>
    public virtual float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon) => damage;

    /// <summary>Lost health but lives.</summary>
    public virtual void Hurt(ChampionPlayer c, Entity? attacker, float damage) { }

    /// <summary>This hit would kill. True keeps the player alive.</summary>
    public virtual bool Survive(ChampionPlayer c, Entity? attacker) => false;

    public virtual void Killed(ChampionPlayer c, Entity victim) { }

    /// <summary>Armor went up.</summary>
    public virtual void GotArmor(ChampionPlayer c, float before) { }

    /// <summary>The number shown next to the ability on the HUD.</summary>
    public virtual int Charges(ChampionPlayer c) => 0;

    protected static QuakeWeaponId Holding(ChampionPlayer c) => c.Smb.Selected;
}

/// <summary>Plays by the normal rules.</summary>
public sealed class PlainBehavior(QuakeChampionId id) : ChampionBehavior(id);
