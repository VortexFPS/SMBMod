using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Gametypes;

internal static class ModeFixture
{
    public const int Peer = 7;

    /// <summary>A server with one more module, which must load without complaint.</summary>
    public static QuakeTestMap Start(ISmbServerModule module, Action<QuakeTestMap>? prepare = null) => Start([module], prepare);

    public static QuakeTestMap Start(ISmbServerModule[] modules, Action<QuakeTestMap>? prepare = null)
    {
        QuakeTestMap map = new(m =>
        {
            foreach (ISmbServerModule module in modules) m.Mod.Modules.Add(module);
            prepare?.Invoke(m);
        }, registerContent: true);
        map.Transport.Peers.Add(Peer);
        // A module that fails to load is dropped from the list.
        foreach (ISmbServerModule module in modules) Assert.Contains(module, map.Mod.Modules);
        return map;
    }

    /// <summary>A monster that stands still.</summary>
    public static Entity Monster(Vector3 origin, float health = 5000f)
    {
        Entity e = Api.Entities.Spawn();
        e.ClassName = "monster_test";
        e.Flags |= EntFlags.Monster;
        e.TakeDamage = DamageMode.Aim;
        e.Solid = Solid.SlideBox;
        e.MoveType = MoveType.None;
        Api.Entities.SetSize(e, new(-16f, -16f, -24f), new(16f, 16f, 45f));
        Api.Entities.SetOrigin(e, origin);
        e.Health = e.MaxHealth = health;
        return e;
    }

    public static void Kill(Entity victim, Entity killer) => Hurt(victim, killer, 100000f);

    public static void Hurt(Entity victim, Entity attacker, float damage)
        => Server.Weapons.Qc.Damage(victim, attacker, attacker, damage, "test");

    public static List<HordeWaveMessage> WaveStates(QuakeTestMap map)
    {
        List<HordeWaveMessage> found = [];
        foreach ((int _, int id, byte[] payload) in map.Transport.Sent)
        {
            if (id != SmbNetEvents.HordeWaveState) continue;
            HordeWaveMessage message = new();
            Assert.True(message.TryRead(payload));
            found.Add(message);
        }
        return found;
    }
}
