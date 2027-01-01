namespace WuberHelper.Core;

/// <summary>
/// An addon whose players the Helper lists: Wuber, and Soulcab, which is made from Wuber and saves the same things under
/// its own name. This is the one place that names them; everything else goes through <see cref="All"/>.
/// </summary>
public sealed record GameAddon(string Name)
{
    public static readonly GameAddon Wuber = new("Wuber");
    public static readonly GameAddon Soulcab = new("Soulcab");

    /// <summary>In the order they are shown, and read for each account folder.</summary>
    public static readonly IReadOnlyList<GameAddon> All = [Wuber, Soulcab];

    public string SavedFileName => Name + ".lua";

    /// <summary>The global table the addon saves, as its .toc names it.</summary>
    public string SavedVariable => Name + "DB";

    /// <summary>
    /// "Send feedback" goes to Wuber's maintainer. What a player writes about another addon is not for them, so it stays
    /// in the saved file.
    /// </summary>
    public bool SendsFeedback => this == Wuber;

    public string TocPath(string clientFolder) => Path.Combine(clientFolder, "Interface", "AddOns", Name, Name + ".toc");

    public static GameAddon? BySavedVariable(string variable) => All.FirstOrDefault(a => a.SavedVariable == variable);
}

/// <summary>An addon found in the game folder; the version is null when its .toc names none.</summary>
public sealed record InstalledAddon(GameAddon Addon, string? Version);

public static class SavedCopies
{
    /// <summary>The game saves every running addon's file at the same logout, one right after the other.</summary>
    public static readonly TimeSpan SameLogout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Soulcab stays off while Wuber runs, but the game saves its file all the same. So when both files of one account
    /// folder were saved at the same logout, Wuber was the one in use and Soulcab's file may hold old values under a new
    /// time: it is made older than Wuber's, and says nothing about which channels work. Otherwise the newer file was in use,
    /// and nothing changes.
    /// </summary>
    public static IReadOnlyList<AccountSnapshot> Arrange(IEnumerable<(string Path, AccountSnapshot Snapshot)> read)
    {
        List<string> folders = new();
        List<AccountSnapshot> snapshots = new();
        foreach ((string path, AccountSnapshot snapshot) in read)
        {
            string folder = Path.GetDirectoryName(path) ?? path;
            int number = folders.FindIndex(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
            if (number < 0)
            {
                number = folders.Count;
                folders.Add(folder);
            }
            snapshots.Add(snapshot with { FolderNumber = number });
        }
        return snapshots.Select(s =>
        {
            if (s.Addon != GameAddon.Soulcab || s.WrittenAtUtc is not DateTime at) return s;
            DateTime? wuberAt = snapshots.FirstOrDefault(o => o.Addon == GameAddon.Wuber && o.FolderNumber == s.FolderNumber)?.WrittenAtUtc;
            if (wuberAt is not DateTime w || (at - w).Duration() > SameLogout) return s;
            return s with { WrittenAtUtc = at < w ? at : w.AddTicks(-1), Channels = [] };
        }).ToList();
    }
}
