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

    private IReadOnlyList<AccountSnapshot> Read(params CharacterChoice[] choices)
    {
        GameInstallInfo info = Find();
        return SavedCopies.Arrange(info.SavedFiles.Select(f => new SavedRead(f, SavedFileReader.ReadFile(f).Snapshot)), info.Addons.Select(a => a.Addon).ToList(), choices);
    }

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
        Assert.Equal("\"Let others pass on my name\" is off in Soulcab", info.ListMeOffText);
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
        Assert.Equal("Listing is off in Wuber and Soulcab", info.ListMeOffText);
        Assert.Equal(3, info.SavedFiles.Count);
        Assert.Equal(2, info.AccountFolderCount);
    }

    [Theory]
    [InlineData(3600)]
    [InlineData(-3600)]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    public void SameCharacterInBoth_IsOnce_AndOffInEitherIsOff(int soulcabLaterSeconds)
    {
        Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        foreach ((bool wuber, bool soulcab) in new[] { (true, true), (true, false), (false, true), (false, false) })
        {
            Save("Wuber", Logout, Char("ivo brightwater", wuber));
            Save("Soulcab", Logout.AddSeconds(soulcabLaterSeconds), Char("Ivo Brightwater", soulcab));
            CharacterRecord c = Assert.Single(CharacterMerge.Merge(Read()));
            Assert.Equal(wuber && soulcab, c.ListMe);
            if (!wuber && !soulcab) Assert.Equal("Listing is off in Wuber and Soulcab", c.OffText);
        }
    }

    [Fact]
    public void OffInTheAddonInUse_NamesItsOwnSwitch_AndCannotBeLifted()
    {
        Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        Save("Wuber", Logout, Char("ivo brightwater", true));
        Save("Soulcab", Logout.AddHours(1), Char("ivo brightwater", false));
        CharacterRecord c = Assert.Single(CharacterMerge.Merge(Read()));
        Assert.Equal(("\"Let others pass on my name\" is off in Soulcab", false), (c.OffText, c.CanLiftOff));
    }

    [Fact]
    public void OptOutInWuberThatIsGone_IsKeptWhenSoulcabStartsFresh_UntilThePlayerTicksIt()
    {
        Install("Soulcab", "1.0.0"); // Wuber was removed; only its saved file is left
        Save("Wuber", Logout, Char("ivo brightwater", false));
        Save("Soulcab", Logout.AddDays(1), Char("ivo brightwater", true));
        var choice = new CharacterChoice { Name = "ivo brightwater", Realm = "EU-PvE", Faction = "H", Role = "d", Ticked = true, WasListed = true };
        var settings = new HelperSettings { Install = new string('a', 32), Characters = [choice] };
        SendPayload Payload() => PayloadBuilder.Build(Read(choice), settings, new Dictionary<(string Realm, string Faction), RealmList>());

        CharacterRecord c = Assert.Single(CharacterMerge.Merge(Read(choice)));
        Assert.Equal(("Turned off in Wuber. Tick to list again.", true), (c.OffText, c.CanLiftOff));
        Assert.Empty(Payload().Chars);
        Assert.Single(Payload().Off);

        choice.OptOutLiftedAt = Logout.AddDays(2);
        Assert.Single(Payload().Chars);

        // Wuber is used again later and still has it off: that counts.
        Save("Wuber", Logout.AddDays(3), Char("ivo brightwater", false));
        Assert.Empty(Payload().Chars);
        Assert.Null(choice.OptOutLiftedAt);
    }

    [Fact]
    public void LiftedOptOut_LastsWhileSoulcabOnlyStandsAside()
    {
        Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        var choice = new CharacterChoice { Name = "ivo brightwater", OptOutLiftedAt = Logout };
        Save("Wuber", Logout.AddDays(1), Char("ivo brightwater", true));
        Save("Soulcab", Logout.AddDays(1).AddSeconds(1), Char("ivo brightwater", false));
        Assert.True(Assert.Single(CharacterMerge.Merge(Read(choice))).ListMe);

        Save("Soulcab", Logout.AddDays(2), Char("ivo brightwater", false));
        Assert.False(Assert.Single(CharacterMerge.Merge(Read(choice))).ListMe);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void UnreadableWuberFile_HoldsSoulcabsCopyBack_UnlessWuberIsGone(bool wuberInstalled, int expected)
    {
        if (wuberInstalled) Install("Wuber", "2.9.9");
        Install("Soulcab", "1.0.0");
        File.WriteAllText(Save("Wuber", Logout, ""), "WuberDB = { broken");
        Save("Soulcab", Logout.AddSeconds(1), Char("ivo brightwater", true));
        Save("Soulcab", Logout, Char("lena duskmoor", true), "ACC2");
        IReadOnlyList<CharacterRecord> all = CharacterMerge.Merge(Read());
        Assert.Equal(expected, all.Count(c => c.Name == "ivo brightwater"));
        Assert.Contains(all, c => c.Name == "lena duskmoor");
    }

    [Fact]
    public async Task FirstSoulcabFile_IsNoticed()
    {
        string wuber = Save("Wuber", Logout, "");
        TaskCompletionSource<string> seen = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using SavedFileWatcher watcher = new(GameFolders.FilesToWatch([wuber]), settleMilliseconds: 50);
        watcher.FileChanged += p => seen.TrySetResult(p);
        string soulcab = Save("Soulcab", DateTime.UtcNow, "");
        Assert.Equal(soulcab, await seen.Task.WaitAsync(TimeSpan.FromSeconds(5)));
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

    [Theory]
    [InlineData("Wuber")]
    [InlineData("Soulcab")]
    public void FeedbackTypedInTheGame_IsNotSent(string addon)
    {
        Install(addon, "1.0.0");
        string path = Save(addon, Logout, """["feedback"] = { { ["id"] = "1765000000-123456", ["at"] = 1765000000, ["ver"] = "1.0.0", ["text"] = "More summons please" } },""");
        Assert.Single(SavedFileReader.ReadFile(path).Snapshot!.Feedback);
        Assert.Empty(Assert.Single(Read()).Feedback);
    }

    [Theory]
    [InlineData("https://helper.wuber.io")]
    [InlineData("https://wuber.io/assets/helper/settings.json")]
    [InlineData("https://soulcab.online.wuber.io")]
    public void TheOriginalServiceIsNeverUsed(string url)
    {
        Assert.False(HelperSettings.IsAllowedSiteUrl(url));
        Assert.All(new[] { ServiceEndpoints.RemoteSettingsUrl, ServiceEndpoints.BuiltIn.Service, ServiceEndpoints.BuiltIn.Lists }, u => Assert.True(HelperSettings.IsAllowedSiteUrl(u)));
        Assert.DoesNotContain("WuberHelper", HelperSettings.DefaultPath);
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
