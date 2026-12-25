using System.Net.Sockets;
using System.Text;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Shop;

/// <summary>
/// Copies public chat, joins and map changes to a chat bot over UDP (chat_grabber.qc). Off unless the operator names a
/// destination. Never sends addresses of players.
/// </summary>
public sealed class QuakeChatRelay(IServerModContext context) : IDisposable
{
    internal static readonly QuakeCvar Destination = new("chat_dest_udp", "", "Send public chat to this host:port over UDP; empty sends nothing"),
        ShowId = new("chat_grabber_show_id", "0", "Put the player's number in front of the relayed chat"),
        ShowMapChange = new("chat_grabber_show_mapchange", "1", "Relay map changes as well");

    private UdpClient? _socket;
    private string _reported = "";

    /// <summary>Sends one line; tests listen here.</summary>
    internal Action<string, string>? SendOverride { get; set; }

    public bool On => Destination.Text.Length != 0;

    public void MapStarted(string map, QuakeSkill skill, string title)
    {
        if (!ShowMapChange.Bool) return;
        Send($"- *Now playing **{map}** [{skill}]{(title.Length != 0 ? $" ({Plain(title)})" : "")}*");
    }

    public void Said(string name, int id, string text)
        => Send((ShowId.Bool ? $"#{id} " : "") + $"<**{Plain(name)}**>: {Plain(text).Replace('"', '\'')}");

    public void Joined(string name) => Send($"*{Plain(name)} has joined the server*");

    public void Left(string name) => Send($"*{Plain(name)} has left the server*");

    /// <summary>Text without color codes and control characters.</summary>
    internal static string Plain(string text)
    {
        StringBuilder plain = new(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '^' && i + 1 < text.Length)
            {
                if (char.IsAsciiDigit(text[i + 1])) { i++; continue; }
                if (text[i + 1] == 'x' && i + 4 < text.Length && text.AsSpan(i + 2, 3).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0) { i += 4; continue; }
                if (text[i + 1] == '^') i++;
            }
            if (!char.IsControl(text[i])) plain.Append(text[i]);
        }
        return plain.ToString();
    }

    private void Send(string message)
    {
        string to = Destination.Text.Trim();
        if (to.Length == 0) return;
        if (SendOverride is { } send) { send(to, message); return; }
        int colon = to.LastIndexOf(':');
        if (colon <= 0 || !ushort.TryParse(to.AsSpan(colon + 1), out ushort port) || port == 0) { Report(to, "it is not host:port"); return; }
        // Quake's connectionless packets start with four 255 bytes, which the listening bots expect.
        byte[] packet = [255, 255, 255, 255, .. Encoding.UTF8.GetBytes(message)];
        _ = SendAsync(_socket ??= new UdpClient(), packet, to[..colon], port);
    }

    private static async Task SendAsync(UdpClient socket, byte[] packet, string host, int port)
    {
        try { await socket.SendAsync(packet, host, port).ConfigureAwait(false); }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            // A chat bot that is not there must not bother the game.
        }
    }

    private void Report(string destination, string problem)
    {
        if (_reported == destination) return;
        _reported = destination;
        context.LogWarning($"{Destination.Name} \"{destination}\" cannot be used: {problem}.");
    }

    public void Dispose()
    {
        _socket?.Dispose();
        _socket = null;
    }
}
