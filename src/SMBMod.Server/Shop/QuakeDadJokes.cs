using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Shop;

/// <summary>Wisdom for players who join (dadjokes.qc): from a web address of the operator's choice, or from the list in the mod.</summary>
public sealed class QuakeDadJokes(IServerModContext context) : IDisposable
{
    public const string Prefix = "^3[Dad Joke] ^7";
    private const int MaxLines = 8, MaxBytes = 4096;

    internal static readonly QuakeCvar Enabled = new("sv_dadjokes", "0", "Tell players a joke when they join"),
        Server = new("sv_dadjokes_server", "", "Web address (http or https) that answers with a joke as plain text; empty uses the mod's own list");

    private static readonly Lazy<string[]> s_jokes = new(static () =>
    {
        using Stream stream = typeof(QuakeDadJokes).Assembly.GetManifestResourceStream("dadjokes.txt")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    });

    private readonly List<(Task<string> Joke, Action<string> Tell)> _waiting = [];
    private HttpClient? _http;

    public static IReadOnlyList<string> All => s_jokes.Value;

    public static string Random() => All[Qc.RandomInt(All.Count)];

    /// <summary>Tells one joke, at once or when the web server has answered.</summary>
    public void Tell(Action<string> tell)
    {
        if (Uri.TryCreate(Server.Text, UriKind.Absolute, out Uri? address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps))
            _waiting.Add((Fetch(address), tell));
        else tell(Prefix + Random());
    }

    /// <summary>Passes on what has arrived. Only this runs on the server's own thread.</summary>
    public void Tick()
    {
        for (int i = _waiting.Count - 1; i >= 0; i--)
        {
            (Task<string> joke, Action<string> tell) = _waiting[i];
            if (!joke.IsCompleted) continue;
            _waiting.RemoveAt(i);
            string[] lines = joke.IsCompletedSuccessfully ? Clean(joke.Result) : [];
            if (joke.IsFaulted) context.LogWarning($"No joke from the web: {joke.Exception!.InnerException!.Message}");
            if (lines.Length == 0) lines = [Random()];
            foreach (string line in lines) tell(Prefix + line);
        }
    }

    internal static string[] Clean(string text)
        => [.. text.Split('\n').Select(static line => string.Concat(line.Where(static c => !char.IsControl(c))).Trim()).Where(static l => l.Length != 0).Take(MaxLines)];

    private async Task<string> Fetch(Uri address)
    {
        _http ??= new HttpClient { Timeout = TimeSpan.FromSeconds(5), MaxResponseContentBufferSize = MaxBytes };
        using HttpRequestMessage request = new(HttpMethod.Get, address);
        request.Headers.Accept.ParseAdd("text/plain");
        using HttpResponseMessage response = await _http.SendAsync(request).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    }

    public void Dispose()
    {
        _waiting.Clear();
        _http?.Dispose();
        _http = null;
    }
}
