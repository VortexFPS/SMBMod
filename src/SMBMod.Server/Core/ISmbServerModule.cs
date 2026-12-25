using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Core;

/// <summary>Handles one kind of message from a client. The first byte, which names the kind, is cut off.</summary>
public delegate void SmbMessageHandler(Player player, ReadOnlySpan<byte> payload);

/// <summary>
/// A part of the mod beside the Quake core, such as weapons, the shop or the Game Boy. Add it to
/// <see cref="SmbQuakeMod.Modules"/> before the mod loads. A module hooks into the game through the context like
/// a mod of its own, and shares the players' states with the core through <see cref="SmbQuakeMod.Game"/>.
/// </summary>
public interface ISmbServerModule
{
    /// <summary>Register hooks, commands and message handlers here.</summary>
    void OnLoad(SmbQuakeMod mod, IServerModContext context);

    /// <summary>The map entities of the core stand.</summary>
    void OnMapStart(string mapName) { }

    /// <summary>Runs after the core's own work of the server frame.</summary>
    void OnTick(float dt) { }

    void OnUnload() { }
}
