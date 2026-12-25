using VortexArena.Common.Framework;
using static SMBMod.Server.Monsters.MonsterRuntime;

namespace SMBMod.Server.Monsters;

/// <summary>What a monster is doing.</summary>
public enum QuakeMonsterState : byte
{
    /// <summary>Stands and looks around.</summary>
    Idle,
    /// <summary>Walks without a path, such as a friend on the way to its owner.</summary>
    Walk,
    /// <summary>Has an enemy and goes after them.</summary>
    Run,
    Melee,
    Missile,
    Pain,
    Death,
    /// <summary>Died in pieces: it will not get up again.</summary>
    Gib,
    /// <summary>Frozen, or a zombie that lies on the ground for a while.</summary>
    Stunned,
    /// <summary>Walks from one <c>path_corner</c> to the next.</summary>
    Patrol,
    /// <summary>Was led off by a <c>path_follow</c>, or takes the way of a <c>path_angry</c> to its enemy.</summary>
    FollowPath,
}

internal sealed partial class Ent
{
    /// <summary>What the animation being played stands for.</summary>
    internal QuakeMonsterState Phase;

    /// <summary>The state with everything taken into account that is not part of the animation.</summary>
    internal QuakeMonsterState MonsterState
    {
        get
        {
            if (Phase == QuakeMonsterState.Gib) return QuakeMonsterState.Gib;
            if (Health <= 0f || Deadflag != 0f) return QuakeMonsterState.Death;
            if (IsFrozen || Phase == QuakeMonsterState.Stunned) return QuakeMonsterState.Stunned;
            if (Phase == QuakeMonsterState.Run && Goalentity.Classname == "path_angry") return QuakeMonsterState.FollowPath;
            if (Phase is not (QuakeMonsterState.Walk or QuakeMonsterState.Idle)) return Phase;
            if (FollowtargetTime > Time && Movetarget) return QuakeMonsterState.FollowPath;
            return Phase == QuakeMonsterState.Walk && Movetarget.Classname == "path_corner" ? QuakeMonsterState.Patrol : Phase;
        }
    }

    internal void StartMelee() => Start(ThMelee, QuakeMonsterState.Melee);

    internal void StartMissile() => Start(ThMissile, QuakeMonsterState.Missile);

    /// <summary>Lets the monster feel a hit. Not every hit makes it flinch: the script decides.</summary>
    internal void StartPain(Ent attacker, float damage, string deathtype)
    {
        if (ThPain is not { } pain) return;
        QuakeMonsterState before = Phase;
        Action<Ent>? step = _think;
        Phase = QuakeMonsterState.Pain;
        pain(this, attacker, damage, deathtype);
        if (Phase == QuakeMonsterState.Pain && _think == step) Phase = before;
    }

    private void Start(Action<Ent>? attack, QuakeMonsterState phase)
    {
        if (attack is null) return;
        Phase = phase;
        attack(this);
    }
}
