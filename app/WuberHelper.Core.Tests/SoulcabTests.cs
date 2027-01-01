using Xunit;

namespace WuberHelper.Core.Tests;

/// <summary>
/// Soulcab is made from Wuber: it has its own folder and its own saved file with the same things in it, and it copies a
/// player's Wuber data once. The Helper works with either one, or with both side by side. All names here are made up.
/// </summary>
public sealed class SoulcabTests : IDisposable
{
    private static readonly DateTime Logout = new(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "wh-soulcab-" + Guid.NewGuid().ToString("N"));
    private string Client => Path.Combine(_root, "_forever_");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private void Install(string addon, string version, int iface = 16001)
    {
        string dir = Path.Combine(Client, "Interface", "AddOns", addon);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, addon + ".toc"), $"## Interface: {iface}\n## Title: {addon}\n## Version: {version}\n");
    }

    private string Save(string addon, DateTime at, string body, string account = "ACC1")
    {
        string dir = Path.Combine(Client, "WTF", "Account", account, "SavedVariables");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, addon + ".lua");
        File.WriteAllText(path, $"{addon}DB = {{\n{body}\n}}\n");
        File.SetLastWriteTimeUtc(path, at);
        return path;
    }

    private static string Char(string name, bool listMe) =>
        $$"""["chars"] = { ["{{name}}"] = { ["ruleset"] = "EU-PvE", ["faction"] = "H", ["drive"] = true, ["starter"] = {{(listMe ? "true" : "false")}} } },""";

    private GameInstallInfo Find() => GameFolders.Find(_root, () => null, Path.Combine(_root, "none"));

    private IReadOnlyList<AccountSnapshot> Read() =>
        SavedCopies.Arrange(Find().SavedFiles.Select(f => (f, SavedFileReader.ReadFile(f).Snapshot!)));

    [Fact]
    public void SoulcabAlone_IsFoundAndRead()
    {
        Install("Soulcab", "1.0.0");
        string saved = Save("Soulcab", Logout, Char("ivo brightwater", true) + """
            ["seenDrivers"] = { ["lena duskmoor"] = { ["name"] = "Lena Duskmoor", ["at"] = 1765000000, ["ruleset"] = "EU-PvE" } },
            """);

        GameInstallInfo info = Find();
        Assert.True(info.Found);
        Assert.Null(info.WuberVersion);
        Assert.Equal(16001, info.InterfaceVersion);
        Assert.Equal("Soulcab 1.0.0", info.AddonsText);
        Assert.Equal("Soulcab", info.ListMePlace);
        Assert.Equal([saved], info.SavedFiles);

        AccountSnapshot snap = Assert.Single(Read());
        Assert.Equal(GameAddon.Soulcab, snap.Addon);
        CharacterRecord c = Assert.Single(snap.Characters);
        Assert.Equal(("ivo brightwater", "EU-PvE", "H", true), (c.Name, c.RealmType, c.Faction, c.WasDriver));
        Assert.Equal("Lena Duskmoor", Assert.Single(snap.Sightings).Name);
    }

    [Fact]
    public void BothInstalled_AreNamed_AndOneAccountFolderCountsOnce()
    {
        Install("Wuber", "2.9.9", 16001);
        Install("Soulcab", "1.0.0", 16002);
        Save("Wuber", Logout, "");
        Save("Soulcab", Logout, "");
        Save("Soulcab", Logout, "", "ACC2");

        GameInstallInfo info = Find();
        Assert.Equal("Wuber 2.9.9 and Soulcab 1.0.0", info.AddonsText);
        Assert.Equal("2.9.9", info.WuberVersion);
        Assert.Equal(16002, info.InterfaceVersion);
        Assert.Equal("the game", info.ListMePlace);
        Assert.Equal(3, info.SavedFiles.Count);
        Assert.Equal(2, info.AccountFolderCount);
    }

    [Theory]
    // Soulcab played alone since: its file is the newer one.
    [InlineData(3600, true, false, false)]
    [InlineData(3600, false, true, true)]
    // Wuber played alone since.
    [InlineData(-3600, true, false, true)]
    // Both saved at one logout: Wuber ran and Soulcab stood aside, whichever file the game wrote last.
    [InlineData(1, true, false, true)]
    [InlineData(1, false, true, false)]
    [InlineData(0, true, false, true)]
    [InlineData(-1, false, true, false)]
    public void SameCharacterInBoth_IsOnce_AndTheAddonInUseDecidesListMe(int soulcabLaterSeconds, bool wuberListMe, bool soulcabListMe, bool expected)
    {
        Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        Save("Wuber", Logout, Char("ivo brightwater", wuberListMe));
        Save("Soulcab", Logout.AddSeconds(soulcabLaterSeconds), Char("Ivo Brightwater", soulcabListMe));

        Assert.Equal(expected, Assert.Single(CharacterMerge.Merge(Read())).ListMe);
    }

    [Fact]
    public void SameLogout_OnlyPairsFilesOfOneAccountFolder()
    {
        Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        Save("Wuber", Logout, Char("ivo brightwater", true), "ACC1");
        Save("Soulcab", Logout.AddSeconds(1), Char("lena duskmoor", true), "ACC2");

        Assert.Equal(Logout.AddSeconds(1), Read().Single(s => s.Addon == GameAddon.Soulcab).WrittenAtUtc);
    }

    [Fact]
    public void ChannelsOfSoulcab_CountOnlyWhenSoulcabWasInUse()
    {
        const string channels = """["chanCycle"] = { ["worlds"] = { ["EU-PvE|H"] = { ["live"] = "WuberNet", ["liveAt"] = 1765000000 } } },""";
        Install("Soulcab", "1.0.0");
        Save("Soulcab", Logout, channels);
        Assert.Equal("WuberNet", Assert.Single(Assert.Single(Read()).Channels).Live);

        Save("Wuber", Logout, "");
        Assert.All(Read(), s => Assert.Empty(s.Channels));
    }

    [Fact]
    public void FeedbackTypedInSoulcab_IsNotReadForSending_WubersStillIs()
    {
        const string feedback = """["feedback"] = { { ["id"] = "1765000000-123456", ["at"] = 1765000000, ["ver"] = "1.0.0", ["text"] = "More summons please" } },""";
        Install("Soulcab", "1.0.0");
        Save("Soulcab", Logout, feedback);
        Assert.Empty(Assert.Single(Read()).Feedback);

        Save("Wuber", Logout, feedback);
        Assert.Single(Read().Single(s => s.Addon == GameAddon.Wuber).Feedback);
    }

    [Fact]
    public async Task BothFilesSavedAtOneLogout_ReportOneChange()
    {
        string wuber = Save("Wuber", Logout, ""), soulcab = Save("Soulcab", Logout, "");
        int count = 0;
        TaskCompletionSource first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using SavedFileWatcher watcher = new([wuber, soulcab], settleMilliseconds: 300);
        watcher.FileChanged += _ => { Interlocked.Increment(ref count); first.TrySetResult(); };

        File.WriteAllText(wuber, "WuberDB = { v = 1 }\n");
        File.WriteAllText(soulcab, "SoulcabDB = { v = 1 }\n");

        await first.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(600);
        Assert.Equal(1, Volatile.Read(ref count));
    }
}
