using System.Numerics;
using System.Text;
using SMBMod.Server.Triggers;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Core;

/// <summary>
/// Tells the players what happens. Clients with the client half of the mod get its own messages; for the others
/// the host's centre prints and effects stand in.
/// </summary>
internal sealed class SmbQuakeOutput(IServerModContext context, QuakeGame game)
{
    private const int MaxChatLength = 200;

    private float _nextHud;

    public void Connect(QuakeTriggerWorld world)
    {
        game.CenterPrinted += SendCenterPrint;
        game.ParticlesSpawned += SendParticles;
        game.Announced += Announce;
        world.ScreenChanged += SendScreen;
        world.MusicChanged += SendMusic;
    }

    /// <summary>Sends every player the status bar of the one they watch, when it changed.</summary>
    public void UpdateHud(float now)
    {
        if (now < _nextHud)
            return;
        _nextHud = now + 1f / Math.Clamp(QuakeCvars.HudRate.Value, 1f, 60f);

        Span<byte> buffer = stackalloc byte[SmbHudSnapshot.MaxSize];
        foreach (QuakePlayerState receiver in game.Players.All)
        {
            if (receiver.Player is not Player { IsBot: false } player)
                continue;
            int peer = context.PeerIdOf(player);
            if (peer < 0)
                continue;
            QuakePlayerState shown = player.IsObserver ? game.Players.Find(player.Spectatee) ?? receiver : receiver;
            SmbHudSnapshot hud = QuakeHud.Build(game, shown, now);
            if (!QuakeHud.IsNews(receiver, hud, now))
                continue;
            int length = hud.Write(buffer);
            if (length > 0 && context.Channel.SendToClient(peer, SmbNetEvents.HudSnapshot, buffer[..length]))
                QuakeHud.Sent(receiver, hud, now);
        }
    }

    private void SendCenterPrint(Entity target, SmbCenterPrint message)
    {
        if (target is not Player { IsBot: false } player)
            return;
        Span<byte> buffer = stackalloc byte[SmbCenterPrint.MaxSize];
        if (!Send(player, SmbNetEvents.CenterPrint, buffer, message.Write(buffer)))
            NotificationSystem.SendCenterRaw(NotifBroadcast.OneOnly, player, message.Text);
    }

    private void SendParticles(SmbParticleEffect effect)
    {
        Span<byte> buffer = stackalloc byte[SmbParticleEffect.Size];
        int length = effect.Write(buffer);
        int reached = length > 0 ? context.Channel.BroadcastToClients(SmbNetEvents.ParticleEffect, buffer[..length]) : 0;
        if (reached < Humans())
            ShowStockEffect(effect);
    }

    private int Humans()
    {
        int humans = 0;
        foreach (QuakePlayerState state in game.Players.All)
        {
            if (state.Player is Player { IsBot: false } player && context.PeerIdOf(player) >= 0)
                humans++;
        }
        return humans;
    }

    /// <summary>The nearest effect of the host. Decoration without one stays invisible to clients without the mod.</summary>
    private static void ShowStockEffect(in SmbParticleEffect effect)
    {
        var origin = new Vector3(effect.X, effect.Y, effect.Z);
        var end = new Vector3(effect.EndX, effect.EndY, effect.EndZ);
        switch (effect.Kind)
        {
            case SmbParticleKind.Explosion or SmbParticleKind.PlasmaExplosion or SmbParticleKind.PoisonExplosion:
                EffectEmitter.TeExplosion(origin);
                break;
            case SmbParticleKind.TarExplosion or SmbParticleKind.LavaSplash:
                EffectEmitter.TeTarExplosion(origin);
                break;
            case SmbParticleKind.TeleportFog:
                EffectEmitter.Emit("TELEPORT", origin);
                break;
            case SmbParticleKind.Gunshot or SmbParticleKind.Spike:
                EffectEmitter.TeGunshot(origin, effect.Count);
                break;
            case SmbParticleKind.Blood or SmbParticleKind.Gib:
                EffectEmitter.TeBlood(origin, Vector3.Zero, effect.Count);
                break;
            case SmbParticleKind.Spark or SmbParticleKind.Electrify:
                EffectEmitter.TeSpark(origin, Vector3.UnitZ * 100f, effect.Count);
                break;
            case SmbParticleKind.Lightning:
                EffectEmitter.TeCsqcLightningArc(origin, end);
                break;
            case SmbParticleKind.Smoke:
                EffectEmitter.Emit("SMOKE_SMALL", origin);
                break;
        }
    }

    private void SendScreen(Entity? target, ScreenChange change)
    {
        var message = new SmbScreenChange(change.Color.X, change.Color.Y, change.Color.Z, change.Alpha, change.Seconds,
            change.FogDensity, change.Shake);
        Span<byte> buffer = stackalloc byte[SmbScreenChange.Size];
        SendOrBroadcast(target, SmbCoreNetEvents.ScreenChange, buffer, message.Write(buffer));
    }

    private void SendMusic(Entity? target, MusicChange change)
    {
        var message = new SmbMusicChange(change.Track, change.Volume, change.FadeIn, change.FadeOut);
        Span<byte> buffer = stackalloc byte[SmbMusicChange.MaxSize];
        SendOrBroadcast(target, SmbCoreNetEvents.MusicChange, buffer, message.Write(buffer));
    }

    private void SendOrBroadcast(Entity? target, int eventId, ReadOnlySpan<byte> buffer, int length)
    {
        if (target is Player player)
            Send(player, eventId, buffer, length);
        else if (target is null && length > 0)
            context.Channel.BroadcastToClients(eventId, buffer[..length]);
    }

    private bool Send(Player player, int eventId, ReadOnlySpan<byte> buffer, int length)
    {
        int peer = context.PeerIdOf(player);
        return peer >= 0 && length > 0 && context.Channel.SendToClient(peer, eventId, buffer[..length]);
    }

    /// <summary>A chat line of the server.</summary>
    private void Announce(string text) => context.ServerCommand("say " + ChatSafe(text));

    /// <summary>
    /// The text without anything a console could read as more than words: players choose their own names, and maps
    /// their own messages.
    /// </summary>
    internal static string ChatSafe(string text)
    {
        var safe = new StringBuilder(Math.Min(text.Length, MaxChatLength));
        foreach (char c in text)
        {
            if (safe.Length == MaxChatLength)
                break;
            safe.Append(c switch
            {
                '"' => '\'',
                ';' => ',',
                '$' or '\\' => '_',
                _ when char.IsControl(c) => ' ',
                _ => c,
            });
        }
        return safe.ToString().Trim();
    }
}
