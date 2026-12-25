using System.Numerics;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class SongTests
{
    [Theory]
    [InlineData("c", 100f, 1f)]
    [InlineData("d", 112.5f, 1f)]
    [InlineData("d+", 118.75f, 1f)]
    [InlineData("f", 131.25f, 1f)]
    [InlineData("a", 168.75f, 1f)]
    [InlineData("c1", 200f, 1f)]
    [InlineData("c0", 50f, 1f)]
    [InlineData("<c", 100f, 0.5f)]
    [InlineData(">>c", 100f, 4f)]
    public void A_word_is_a_note(string word, float pitch, float speed)
    {
        (float? found, float factor) = SongReader.Read(word);
        Assert.Equal(pitch, found!.Value, 2);
        Assert.Equal(speed, factor, 3);
    }

    private static string Letters(string song) => string.Concat(SongReader.Typed(song.Split(' '), 60f).Notes.Select(static n => n.Pitch switch { 100f => 'c', 112.5f => 'd', 125f => 'e', _ => '?' }));

    [Fact]
    public void Repeats_run_twice_with_their_endings()
    {
        Assert.Equal("cdcde", Letters("|: c d :| e"));
        Assert.Equal("cde", Letters("c d e"));
        (List<SongNote> notes, float length) = SongReader.Typed(["c", "x", ">d"], 120f);
        Assert.Equal([0f, 1f], notes.Select(static n => n.Time));
        Assert.Equal(1.25f, length, 3);
        SongReader.Typed(["|:", "c", ":|", "|:", ":|", ":|"], 60f); // comes to an end
    }

    [Fact]
    public void Song_files_follow_their_tempo()
    {
        string[] lines = ["0, 0, Header, 1, 2, 100", "1, 0, Start_track", "1, 0, Tempo, 1000000", "2, 0, Control_c, 0, 7, 127", "2, 0, Note_on_c, 0, 81, 90", "2, 50, Note_on_c, 0, 81, 0",
            "1, 100, Tempo, 500000", "2, 200, Note_on_c, 0, 69, 90", "2, 200, Note_on_c, 0, 20, 90", "0, 0, End_of_file", "nonsense"];
        (List<SongNote> notes, _) = SongReader.File(lines, 20f)!.Value;
        Assert.Equal([0f, 1.5f], notes.Select(static n => n.Time));
        Assert.Equal([200f, 100f], notes.Select(static n => n.Pitch));
        Assert.Null(SongReader.File(["hello"], 20f));
    }

    private static Player Musician(QuakeTestMap map, string name, QuakeWeaponId instrument, float x)
    {
        Player player = map.Join(name).Player;
        map.Place(player, new Vector3(x, 0f, 32f));
        QuakeWeaponRegistry.Give(player, instrument, ammo: false);
        QuakeWeaponRegistry.Select(player, instrument, force: true);
        map.Run(0.1f);
        return player;
    }

    [Fact]
    public void Playing_needs_an_instrument()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        Player player = map.Join().Player;
        Assert.Contains("instrument", m.Songs.Command(player, ["120", "c", "d"]), StringComparison.Ordinal);
        Assert.False(m.Songs.IsPlaying(player));
    }

    [Fact]
    public void Songs_are_played_joined_and_conducted()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        Player piano = Musician(map, "mario", QuakeWeaponId.Piano, -300f), tuba = Musician(map, "luigi", QuakeWeaponId.Tuba, 0f), wand = Musician(map, "peach", QuakeWeaponId.Wand, 300f);
        List<(Player Who, float Pitch)> heard = [];
        m.Songs.NotePlayed += (who, note) => heard.Add((who, note.Pitch));
        Assert.Equal("Playing.", m.Songs.Command(piano, ["120 c d e c"]));
        map.Run(0.6f);
        Assert.Equal([100f, 112.5f], heard.Select(static h => h.Pitch));
        m.Songs.Command(tuba, ["copy"]);
        map.Run(2f);
        Assert.Equal(2, heard.Count(h => h.Who == tuba));
        Assert.False(m.Songs.IsPlaying(piano) || m.Songs.IsPlaying(tuba));

        heard.Clear();
        m.Songs.Command(wand, ["120", "c", "d"]);
        map.Run(0.2f);
        Assert.Equal([piano, tuba, wand], heard.Select(static h => h.Who).OrderBy(static p => p.Origin.X));
        m.Songs.Command(piano, ["stop"]);
        Assert.False(m.Songs.IsPlaying(piano));
        Assert.Contains("no songs", m.Songs.Command(piano, ["list"]), StringComparison.Ordinal);
    }

    [Fact]
    public void Only_files_of_the_song_folder_are_read()
    {
        string folder = Directory.CreateTempSubdirectory("smb-songs").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "midis"));
            string[] song = ["0, 0, Header, 1, 1, 100", "1, 0, Note_on_c, 0, 81, 90"];
            File.WriteAllLines(Path.Combine(folder, "midis", "Tune.txt"), song);
            File.WriteAllLines(Path.Combine(folder, "secret.txt"), song);
            QuakeGametypesModule m = new();
            using QuakeTestMap map = ModeFixture.Start(m);
            Player player = Musician(map, "mario", QuakeWeaponId.Piano, 0f);
            SongPlayer songs = new(folder);
            Assert.Equal("Songs: Tune", songs.Command(player, ["list"]));
            Assert.NotNull(songs.PlayFile(player, "../secret"));
            map.Run(1.1f);
            Assert.Null(songs.PlayFile(player, "tune"));
            Assert.True(songs.IsPlaying(player));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
