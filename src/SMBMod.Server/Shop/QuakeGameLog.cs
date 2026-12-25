using System.Globalization;
using SMBMod.Server.Core;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Shop;

/// <summary>
/// The mod's lines for the event log (gamelog.qc). The server writes its own events, such as joins and frags, by the same
/// settings; a mod cannot write into that file, so these lines go to a file of their own in the mod's <c>logs</c> folder.
/// </summary>
public sealed class QuakeGameLog(IServerModContext context) : IDisposable
{
    private static readonly QuakeCvar Enabled = new("sv_eventlog", "0", ""), Files = new("sv_eventlog_files", "0", ""),
        Console = new("sv_eventlog_console", "0", ""), Counter = new("sv_eventlog_files_counter", "0", ""),
        Prefix = new("sv_eventlog_files_nameprefix", "ServerLog-", ""), Suffix = new("sv_eventlog_files_namesuffix", ".log", ""),
        Timestamps = new("sv_eventlog_files_timestamps", "1", "");

    private StreamWriter? _file;
    private bool _opened;

    public string? FilePath { get; private set; }

    /// <summary>Writes one event, for example <c>:vote:vyes:3:0:1:0:2</c>.</summary>
    public void Echo(string line)
    {
        if (!Enabled.Bool) return;
        line = new string([.. line.Select(static c => char.IsControl(c) ? ' ' : c)]);
        if (Console.Bool) context.LogInfo(line);
        if (!Files.Bool) return;
        try
        {
            if (!_opened) Open();
            if (_file is null) return;
            if (Timestamps.Bool) _file.WriteLine(":time:" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            _file.WriteLine(line);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            context.LogWarning($"The event log cannot be written: {e.Message}");
            Dispose();
            _opened = true;
        }
    }

    private void Open()
    {
        _opened = true;
        if (context.ModDirectory is not { } directory) return;
        string name = Safe(Prefix.Text) + Counter.Int.ToString("D8", CultureInfo.InvariantCulture) + "-quake" + Safe(Suffix.Text);
        directory = Path.Combine(directory, "logs");
        Directory.CreateDirectory(directory);
        FilePath = Path.Combine(directory, name);
        _file = new StreamWriter(FilePath, append: true) { AutoFlush = true };
        _file.WriteLine(":logversion:3");
    }

    private static string Safe(string part) => string.Concat(part.Select(static c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_'));

    /// <summary>Ends the file; the next event starts a new one.</summary>
    public void Dispose()
    {
        _file?.Dispose();
        _file = null;
        _opened = false;
    }
}
