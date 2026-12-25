using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Monsters;

/// <summary>What the monster scripts make players see and hear.</summary>
internal static partial class MonsterRuntime
{
    private const string Silence = "misc/null.wav";

    /// <summary>What a monster shows that no particle effect covers: the name of the effect, where, and its numbers.</summary>
    internal static event Action<string, Vector3, object[]>? Shown;

    // ---- sounds -------------------------------------------------------------------------------------------------------

    private static string Sample(string sample) => sample.Length == 0 || Path.HasExtension(sample) ? sample : sample + ".wav";

    /// <param name="pitch">Percent; 0 for normal.</param>
    internal static void PlaySound(Ent self, float channel, string sample, float volume, float attenuation, float pitch = 0f, float flags = 0f)
    {
        sample = Sample(sample);
        if (sample is "" or Silence) { StopSound(self, channel); return; }
        if (self.HostOrNull is { } host)
            Qc.Sound(host, (SoundChannel)(int)channel, sample, volume, attenuation, false, pitch > 0f ? pitch / 100f : 1f);
    }

    internal static void PlaySoundAt(Ent self, Vector3 origin, float channel, string sample, float volume, float attenuation)
    {
        sample = Sample(sample);
        if (sample is not ("" or Silence)) Api.Sound.PlayAt(origin, (SoundChannel)(int)channel, sample, volume, attenuation);
    }

    /// <summary>A sound that is not repeated faster than twice a second.</summary>
    internal static bool SpamSound(Ent self, float channel, string sample, float volume, float attenuation)
    {
        if (Time <= self.Spamtime) return false;
        self.Spamtime = Time + 0.5f;
        PlaySound(self, channel, sample, volume, attenuation);
        return true;
    }

    internal static void StopSound(Ent self, float channel)
    {
        if (self.HostOrNull is { } host) Api.Sound.Stop(host, (SoundChannel)(int)channel);
    }

    // ---- particles ----------------------------------------------------------------------------------------------------

    internal static void SendEffect(QuakeEffectId effect, Vector3 origin, Vector3 velocity, float count)
        => Qc.Effect(effect, origin, velocity, Math.Max(1, (int)count));

    internal static QuakeEffectId ParticleEffect(string name) => EffectsByName.GetValueOrDefault(name, QuakeEffectId.None);

    private static readonly Dictionary<string, QuakeEffectId> EffectsByName = MapEffects();

    private static Dictionary<string, QuakeEffectId> MapEffects()
    {
        Dictionary<string, QuakeEffectId> names = new(StringComparer.OrdinalIgnoreCase);
        foreach (QuakeEffectId id in Enum.GetValues<QuakeEffectId>())
            if (QuakeEffects.NameOf(id) is { Length: > 0 } name) names.TryAdd(name, id);
        return names;
    }

    /// <summary>Quake's single coloured specks; the two reds of blood and everything else.</summary>
    internal static void Particle(Vector3 origin, Vector3 velocity, float color, float count)
    {
        if (color is >= 64f and < 80f) SendEffect(QuakeEffectId.TeBlood, origin, velocity, count);
        else Game.Beam(SmbParticleKind.Spark, origin, origin + velocity, (int)count, (byte)color);
    }

    internal static void TeExplosion(Vector3 origin) => SendEffect(QuakeEffectId.TeExplosion, origin, Vector3.Zero, 1);
    internal static void TeExplosion2(Vector3 origin, float color, float colors) => Game.Particles(SmbParticleKind.Explosion, origin, 1, (byte)color);
    internal static void TeTarexplosion(Vector3 origin) => Game.Particles(SmbParticleKind.TarExplosion, origin);
    internal static void TeTeleport(Vector3 origin) => Game.Particles(SmbParticleKind.TeleportFog, origin);
    internal static void TeLavasplash(Vector3 origin) => Game.Particles(SmbParticleKind.LavaSplash, origin);
    internal static void TeGunshot(Vector3 origin) => Qc.Gunshot(origin);
    internal static void TeSpike(Vector3 origin) => SendEffect(QuakeEffectId.TeSpike, origin, Vector3.Zero, 1);
    internal static void TeSuperspike(Vector3 origin) => SendEffect(QuakeEffectId.TeSuperspike, origin, Vector3.Zero, 1);
    internal static void TeWizspike(Vector3 origin) => SendEffect(QuakeEffectId.TeWizspike, origin, Vector3.Zero, 1);
    internal static void TeKnightspike(Vector3 origin) => SendEffect(QuakeEffectId.TeKnightspike, origin, Vector3.Zero, 1);
    internal static void TeBlood(Vector3 origin, Vector3 velocity, float count) => SendEffect(QuakeEffectId.TeBlood, origin, velocity, count);
    internal static void TeBeam(Ent owner, Vector3 start, Vector3 end) => Game.Beam(SmbParticleKind.Beam, start, end, duration: 0.2f);
    internal static void SendCSQCLightningBeam(Vector3 start, Vector3 end) => Qc.Lightning(start, end);

    /// <summary><c>spawn_tfog</c>: the flash and one of five sounds of a teleport.</summary>
    internal static void SpawnTfog(Vector3 origin)
    {
        PlaySoundAt(World, origin, ChTrigger, Qc.Pick("misc/r_tele{0}.wav", 5), 1f, AttenNorm);
        TeTeleport(origin);
    }

    /// <summary>
    /// The messages with which the original told its clients to draw something by hand. Each becomes the particle effects
    /// that come closest, and <see cref="Shown"/> passes it on for a client that can do more.
    /// </summary>
    internal static void Broadcast(string name, params object[] args)
    {
        Vector3 origin = args.Length != 0 && args[0] is Vector3 first ? first : Vector3.Zero;
        switch (name)
        {
            case "finale":
                if (args[0] is string { Length: > 0 } text) Game.CenterPrintAll(text, SmbCenterPrintStyle.Bold, 10f);
                break;
            case "starbeam":
                Game.Beam(SmbParticleKind.Beam, origin, (Vector3)args[1], duration: 0.2f);
                break;
            case "empress_lance_telegraph":
                Game.Beam(SmbParticleKind.Beam, origin, (Vector3)args[1], duration: 0.1f);
                break;
            case "armagon_shockwave":
                SendEffect(QuakeEffectId.ArmagonShockwave, origin, Vector3.Zero, 1);
                break;
            case "dog_grid":
                Game.Particles(SmbParticleKind.Spark, origin, 16);
                break;
            default:
                // Somebody large bursts.
                SendEffect(QuakeEffectId.Gib, origin, Vector3.Zero, 1);
                SendEffect(QuakeEffectId.TeBlood, origin, args.Length > 3 && args[3] is Vector3 way ? way : Vector3.Zero, 100);
                break;
        }
        Shown?.Invoke(name, origin, args);
    }

    /// <summary>The look of a projectile; <paramref name="shape"/> decides its model.</summary>
    internal static void CsqcProjectile(Ent self, bool clientAnimate, QuakeProjectileId shape, bool culled)
    {
        if (self.HostOrNull is not { } host) return;
        host.Smb().Look = shape;
        string model = QuakeModels.PathOf(QuakeProjectiles.Get(shape).Model);
        if (model.Length != 0) SetModel(self, model);
    }

    /// <summary>Marks an entity that a client draws in its own way.</summary>
    internal static void LinkVisual(Ent self, string kind) => self.Visual = kind;

    internal static void LightStyle(float style, string pattern) => Shown?.Invoke("lightstyle", Vector3.Zero, [style, pattern]);

    internal static void ModelUpdate(Ent self) { }

    internal static Vector3 HslToRgb(Vector3 hsl)
    {
        float hue = hsl.X, s = hsl.Y, l = hsl.Z;
        float high = l <= 0.5f ? l * (1f + s) : l + s - l * s, low = 2f * l - high;
        return new Vector3(Channel(hue + 2f), Channel(hue), Channel(hue - 2f));

        float Channel(float h)
        {
            h = (h % 6f + 6f) % 6f;
            return h < 1f ? low + (high - low) * h : h < 3f ? high : h < 4f ? low + (high - low) * (4f - h) : low;
        }
    }

    // ---- status effects -----------------------------------------------------------------------------------------------

    internal static bool StatusActive(QuakeStatusEffectId id, Ent self) => self && StatusEffectManager.IsActive(self.Host, id);

    /// <summary>When the effect ends.</summary>
    internal static float StatusTime(QuakeStatusEffectId id, Ent self)
        => self && StatusEffectManager.IsActive(self.Host, id) ? Time + StatusEffectManager.Remaining(self.Host, id) : 0f;

    /// <param name="until">The time at which it ends.</param>
    internal static void StatusApply(QuakeStatusEffectId id, Ent self, float until, float flags)
    {
        if (self) StatusEffectManager.Apply(self.Host, id, until - Time);
    }

    internal static void StatusRemove(QuakeStatusEffectId id, Ent self, float removal)
    {
        if (self) StatusEffectManager.Remove(self.Host, id, (EffectRemoval)(int)removal);
    }

    internal static void StatusClear(Ent self)
    {
        if (self) StatusEffectManager.RemoveAll(self.Host);
    }

    /// <summary>Prints on one player's screen; nothing for anybody else.</summary>
    internal static void CenterPrint(Ent player, string text) => Game.CenterPrint(player.HostOrNull, text);
}
