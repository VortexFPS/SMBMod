using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.StatusEffects;

/// <summary>The blood globes a player with Vampirism knocks out of whatever they kill. Each heals five, past the maximum.</summary>
public static class VampireGlobe
{
    public const string ClassName = "vampire_globe";
    private const float Healing = 5f, HomeRange = 250f, HomeSpeed = 600f, BlinkTime = 4f;

    /// <summary>One to four globes at the victim, for this player only.</summary>
    public static void Drop(Entity victim, Entity owner)
    {
        for (int i = 1 + Qc.RandomInt(4); i > 0; i--)
        {
            Entity globe = Qc.Spawn(ClassName, victim.Origin + new Vector3(0f, 0f, 24f), owner);
            Api.Entities.SetModel(globe, "progs/item_vampglobe.mdl");
            Api.Entities.SetSize(globe, new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 24f));
            Api.Entities.SetOrigin(globe, globe.Origin);
            globe.Velocity = new Vector3(Qc.Crandom() * 150f, Qc.Crandom() * 150f, 300f + Qc.Random() * 100f);
            globe.MoveType = MoveType.Toss;
            globe.Solid = Solid.Trigger;
            float left = StatusEffectManager.Remaining(owner, QuakeStatusEffectId.Vampirism);
            globe.Smb().Wait = Qc.Time + (float.IsPositiveInfinity(left) ? 60f : MathF.Max(0f, left - BlinkTime));
            globe.Touch = Pickup;
            Qc.ThinkIn(globe, 0.1f, Think);
        }
    }

    private static void Pickup(Entity globe, Entity toucher)
    {
        if (globe.IsFreed || toucher != globe.Owner || !Qc.IsAlive(toucher)) return;
        Qc.Heal(toucher, Healing, true);
        toucher.Smb().HealthRotCheck = Qc.Time + 5f;
        Qc.Sound(toucher, SoundChannel.Item, $"items/vamppickup{1 + Qc.RandomInt(3)}.wav");
        Qc.Remove(globe);
    }

    private static void Think(Entity globe)
    {
        float over = Qc.Time - globe.Smb().Wait;
        if (globe.Owner is not { IsFreed: false } owner || !Qc.IsAlive(owner) || over >= BlinkTime) { Qc.Remove(globe); return; }
        if (over > 0f) globe.Alpha = globe.Alpha < 1f ? 1f : 0.3f;
        Vector3 to = owner.Origin - globe.Origin;
        if (to.Length() < HomeRange)
        {
            globe.MoveType = MoveType.Noclip;
            globe.Velocity = QMath.Normalize(to) * HomeSpeed;
        }
        else globe.MoveType = MoveType.Toss;
        Qc.ThinkIn(globe, 0.1f, Think);
    }
}
