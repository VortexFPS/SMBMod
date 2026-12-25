using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using static SMBMod.Server.Monsters.MonsterRuntime;

namespace SMBMod.Server.Monsters;

/// <summary>Tells each client about the boss near them and the monsters they see.</summary>
internal sealed class QuakeMonsterOutput(SmbQuakeMod mod, IServerModContext context)
{
    private const float BossInterval = 0.1f, PlateInterval = 0.2f, ResendInterval = 1f;
    private const float BossRange = 2048f, PlateRange = 1500f;
    private const int MostPlates = 32;

    private sealed class Receiver
    {
        public byte[] Boss = [];
        public float BossSentAt;
        public bool ShowsBoss, ShowsPlates;
    }

    private readonly Dictionary<Entity, Receiver> _receivers = new(ReferenceEqualityComparer.Instance);
    private readonly HordeWaveMessage _boss = new();
    private readonly NameplatesMessage _plates = new();
    private float _nextBoss, _nextPlates;

    internal void Update(float now)
    {
        bool boss = now >= _nextBoss, plates = now >= _nextPlates;
        if (!boss && !plates) return;
        if (boss) _nextBoss = now + BossInterval;
        if (plates) _nextPlates = now + PlateInterval;
        // The waves of the Horde send their own bosses along with the wave.
        boss &= !SmbRules.Horde;

        List<Ent> bars = boss && Cvars.Bossbars != 0f ? Each(Lists.Bossbars) : [];
        List<Ent> monsters = plates && Cvars.Nameplates ? MonsterEnts() : [];
        foreach (Entity gone in _receivers.Keys.Where(static player => player.IsFreed).ToArray()) _receivers.Remove(gone);
        foreach (QuakePlayerState state in mod.Game.Players.All)
        {
            if (state.Player is not Player { IsBot: false } player || context.PeerIdOf(player) is var peer && peer < 0) continue;
            if (!_receivers.TryGetValue(player, out Receiver? receiver)) _receivers[player] = receiver = new Receiver();
            Entity eyes = player.IsObserver && player.Spectatee is { } watched ? watched : player;
            if (boss) SendBoss(peer, receiver, eyes, bars, now);
            if (plates) SendPlates(peer, receiver, eyes, monsters);
        }
    }

    // ---- bosses -------------------------------------------------------------------------------------------------------

    /// <summary>The boss whose bar a player sees: the closest one, from further away once it fights.</summary>
    internal static Ent BossFor(Entity eyes, List<Ent> bars)
    {
        Ent closest = World;
        float least = float.MaxValue;
        foreach (Ent bar in bars)
        {
            if (!bar.Owner || bar.Owner.Health <= 0f) continue;
            float range = bar.Monsterdef.WaypointDistance is > 0f and var own ? own : BossRange;
            if (((int)bar.State & QuakeMonsterAi.BossAggro) == 0) range *= 0.5f;
            float distance = Vector3.Distance(eyes.Origin, bar.Owner.Origin);
            if (distance > range || distance >= least) continue;
            least = distance;
            closest = bar;
        }
        return closest;
    }

    private void SendBoss(int peer, Receiver receiver, Entity eyes, List<Ent> bars, float now)
    {
        Ent bar = BossFor(eyes, bars);
        // Tower defence uses the same message: without a boss of ours there is nothing to say.
        if (!bar && !receiver.ShowsBoss) return;
        _boss.Flags = WaveFlags.None;
        _boss.BossHealth = _boss.BossHealthMax = 0f;
        _boss.BossName.Set("");
        _boss.BossDescription.Set("");
        if (bar)
        {
            _boss.Flags = WaveFlags.Boss | (((int)bar.State & QuakeMonsterAi.BossFrozen) != 0 ? WaveFlags.BossFrozen : 0);
            _boss.BossHealth = MathF.Max(0f, bar.Owner.Health);
            _boss.BossHealthMax = MathF.Max(bar.Owner.MaxHealth, 1f);
            _boss.BossName.Set(NameOf(bar.Owner));
            _boss.BossDescription.Set(bar.Monsterdef.Description);
        }
        PacketWriter w = new(stackalloc byte[SmbPackets.MaxServerPayload]);
        _boss.Write(ref w);
        if (bar && now < receiver.BossSentAt + ResendInterval && w.Written.SequenceEqual(receiver.Boss)) return;
        receiver.Boss = w.Written.ToArray();
        receiver.BossSentAt = now;
        receiver.ShowsBoss = bar;
        context.Channel.SendToClient(peer, SmbNetEvents.HordeWaveState, w.Written);
    }

    // ---- names --------------------------------------------------------------------------------------------------------

    private void SendPlates(int peer, Receiver receiver, Entity eyes, List<Ent> monsters)
    {
        Fill(_plates, eyes, monsters);
        if (_plates.Count == 0 && !receiver.ShowsPlates) return;
        receiver.ShowsPlates = _plates.Count > 0;
        PacketWriter w = new(stackalloc byte[SmbPackets.MaxServerPayload]);
        _plates.Write(ref w);
        context.Channel.SendToClient(peer, SmbNetEvents.Nameplates, w.Written);
    }

    internal static void Fill(NameplatesMessage plates, Entity eyes, List<Ent> monsters)
    {
        plates.Count = 0;
        Vector3 from = eyes.Origin + eyes.ViewOfs;
        List<(float Distance, Ent Monster)> near = [];
        foreach (Ent self in monsters)
        {
            const int Nameless = MonsterBit.Decoy | MonsterBit.Controller;
            if (!self || self.Health <= 0f || self.Solid == SolidNot || self.Monsterdef == null || (self.Monsterdef.Spawnflags & Nameless) != 0) continue;
            float distance = Vector3.DistanceSquared(self.Origin, eyes.Origin);
            if (distance <= PlateRange * PlateRange) near.Add((distance, self));
        }
        near.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));
        foreach ((_, Ent self) in near)
        {
            if (plates.Count >= MostPlates) return;
            if (Qc.Hit(Qc.Trace(from, self.Origin + self.ViewOfs, eyes, MoveFilter.WorldOnly))) continue;
            Nameplate plate = plates.Plates[plates.Count++];
            plate.EntityIndex = self.Host.Index;
            plate.Flags = NameplateFlags.Monster
                | ((self.Monsterdef.Spawnflags & MonsterBit.Boss) != 0 ? NameplateFlags.Boss : 0)
                | (IsFriend(self, eyes) ? NameplateFlags.Friend : 0);
            plate.Health = (int)Math.Clamp(MathF.Ceiling(self.Health / MathF.Max(1f, MathF.Max(self.MaxHealth, self.Health)) * 100f), 1f, 100f);
            plate.Armor = 0;
            plate.Name.Set(NameOf(self));
        }
    }

    private static bool IsFriend(Ent self, Entity player)
        => self.Charmed && (self.Charmer == Ent.Of(player) || Coop && IsPlayer(self.Charmer));

    private static string NameOf(Ent self) => self.Host.NetName.Length != 0 ? self.Host.NetName : self.Monsterdef.Name;
}
