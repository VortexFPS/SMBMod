using System.Numerics;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Weapons;

/// <summary>
/// One hand of one player: the QuakeC <c>.weaponentity</c>. Holds the refire timer, the steps of the running attack
/// animation and the counters weapons keep between shots. Everything here is forgotten when the weapon is put away, except
/// the refire timer.
/// </summary>
public sealed class WeaponContext(Entity actor, int slot)
{
    private readonly List<(float Time, Action Step)> _steps = [];

    public Entity Actor { get; } = actor;
    public int Slot { get; } = slot;
    public QuakeWeaponId Weapon { get; private set; }
    /// <summary>No new attack starts before this time.</summary>
    public float AttackFinished;

    // Free for the weapon that is up.
    public int Count;
    public float Charge, Time1, Time2;
    public bool Held, AltHeld, Flag;
    public Entity? Linked;

    public bool Ready => Qc.Time >= AttackFinished;
    public Axes View => Qc.View(Actor);
    public bool Busy => _steps.Count != 0;

    /// <summary>How far to the right of the view this hand's shots start; both hands matter only when holding two guns.</summary>
    public float Side { get; internal set; }

    /// <summary>Forget the previous weapon's state and get ready for this one.</summary>
    public void Raise(QuakeWeaponId weapon)
    {
        Cancel();
        Weapon = weapon;
        Count = 0;
        Charge = Time1 = Time2 = 0f;
        Held = AltHeld = Flag = false;
        Linked = null;
    }

    /// <summary>A later step of the attack (QuakeC animation frames are 0.1 s each). Dropped if the weapon changes.</summary>
    public void After(float delay, Action step) => _steps.Add((Qc.Time + delay, step));

    public void Cancel() => _steps.Clear();

    /// <summary><c>weapon_prepareattack</c>: start the refire wait. A continuous attack keeps its exact rhythm.</summary>
    public void Prepare(float attackTime)
    {
        if (Qc.HasPassive(Actor, QuakePassive.Adrenalin)) attackTime *= 0.8f;
        SmbState s = Actor.Smb();
        attackTime *= s.AttackInterval;
        if (s.MeleeInterval != 1f && QuakeWeapons.Get(Weapon).Has(QuakeWeaponFlags.Melee)) attackTime *= s.MeleeInterval;
        if (AttackFinished < Qc.Time - Qc.FrameTime * 1.5f) AttackFinished = Qc.Time;
        AttackFinished += attackTime;
    }

    /// <summary>Runs the steps that are due, in order. A step may add or cancel others.</summary>
    public void RunSteps()
    {
        while (_steps.Count != 0)
        {
            int next = 0;
            for (int i = 1; i < _steps.Count; i++)
                if (_steps[i].Time < _steps[next].Time) next = i;
            if (_steps[next].Time > Qc.Time + 0.0001f) return;
            Action step = _steps[next].Step;
            _steps.RemoveAt(next);
            step();
        }
    }

    // ---- shorthands the weapons use ----------------------------------------------------------------------------------

    public Vector3 ShotOrigin(in Axes v) => Qc.ShotOrigin(Actor, v, Side);
    public Vector3 Eye => Actor.Origin + Actor.ViewOfs;
}
