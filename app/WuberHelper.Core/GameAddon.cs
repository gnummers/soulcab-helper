namespace WuberHelper.Core;

/// <summary>
/// An addon whose players the Helper lists: Wuber, and Soulcab, which is made from Wuber and saves the same things under
/// its own name. This is the one place that names them; everything else goes through <see cref="All"/>.
/// <paramref name="ListMeSetting"/> is what the addon calls the switch it saves as "starter".
/// </summary>
public sealed record GameAddon(string Name, string ListMeSetting)
{
    public static readonly GameAddon Wuber = new("Wuber", "List me");
    public static readonly GameAddon Soulcab = new("Soulcab", "Let others pass on my name");

    /// <summary>In the order they are shown, and read for each account folder.</summary>
    public static readonly IReadOnlyList<GameAddon> All = [Wuber, Soulcab];

    public string SavedFileName => Name + ".lua";

    /// <summary>The global table the addon saves, as its .toc names it.</summary>
    public string SavedVariable => Name + "DB";

    /// <summary>
    /// Whether the list service takes what the player typed in this addon's "Send feedback" box. Soulcab's service takes none
    /// yet, and words about Wuber are not for it, so all of it stays in the saved file.
    /// </summary>
    public bool SendsFeedback => false;

    public string TocPath(string clientFolder) => Path.Combine(clientFolder, "Interface", "AddOns", Name, Name + ".toc");

    public static GameAddon? BySavedVariable(string variable) => All.FirstOrDefault(a => a.SavedVariable == variable);
}

/// <summary>An addon found in the game folder; the version is null when its .toc names none.</summary>
public sealed record InstalledAddon(GameAddon Addon, string? Version);

/// <summary>One saved file as it was read; no snapshot when it could not be.</summary>
public sealed record SavedRead(string Path, AccountSnapshot? Snapshot);

/// <summary>Brings the files of both addons together before their characters are merged.</summary>
public static class SavedCopies
{
    /// <summary>The game saves every running addon's file at the same logout, one right after the other.</summary>
    public static readonly TimeSpan SameLogout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The snapshots, with three things settled that one file alone cannot tell:
    /// <para>In use: Soulcab stays off while Wuber runs, but the game saves its file all the same. When both files of an account
    /// folder were saved at one logout, Soulcab's may hold old values under a new time. It is made older than Wuber's and
    /// says nothing about channels.</para>
    /// <para>Not readable: when an installed addon's file cannot be read, the other addon's file in that folder is held back,
    /// because the missing one may say that a character is not to be listed.</para>
    /// <para>Turned off: a character turned off in either addon is off, whichever file is newer, because a newly installed addon
    /// starts with it on. Only the player's own tick in the Helper (<see cref="CharacterChoice.OptOutLiftedAt"/>) sets
    /// that aside, until the addon is used again and still has it off.</para>
    /// </summary>
    /// <param name="installed">The addons in the game folder; empty when not known, which counts as all of them.</param>
    public static IReadOnlyList<AccountSnapshot> Arrange(IEnumerable<SavedRead> read, IReadOnlyList<GameAddon> installed, IReadOnlyList<CharacterChoice> choices)
    {
        bool IsInstalled(GameAddon a) => installed.Count == 0 || installed.Contains(a);
        List<AccountSnapshot> snapshots = new();
        HashSet<AccountSnapshot> stoodAside = new(ReferenceEqualityComparer.Instance);
        int number = 0;
        foreach (IGrouping<string, SavedRead> folder in read.GroupBy(r => Path.GetDirectoryName(r.Path) ?? r.Path, StringComparer.OrdinalIgnoreCase))
        {
            int folderNumber = number++;
            if (folder.Any(r => r.Snapshot is null && GameAddon.All.Any(a => IsInstalled(a)
                && string.Equals(a.SavedFileName, Path.GetFileName(r.Path), StringComparison.OrdinalIgnoreCase)))) continue;
            DateTime? wuberAt = folder.FirstOrDefault(r => r.Snapshot?.Addon == GameAddon.Wuber)?.Snapshot!.WrittenAtUtc;
            foreach (SavedRead r in folder)
            {
                if (r.Snapshot is null) continue;
                AccountSnapshot s = r.Snapshot with { FolderNumber = folderNumber };
                if (s.Addon is not { SendsFeedback: true }) s = s with { Feedback = [] };
                if (s.Addon == GameAddon.Soulcab && s.WrittenAtUtc is DateTime at && wuberAt is DateTime w && (at - w).Duration() <= SameLogout)
                {
                    s = s with { WrittenAtUtc = at < w ? at : w.AddTicks(-1), Channels = [] };
                    stoodAside.Add(s);
                }
                snapshots.Add(s);
            }
        }
        return TurnedOffInEither(snapshots, stoodAside, IsInstalled, choices);
    }

    private static List<AccountSnapshot> TurnedOffInEither(List<AccountSnapshot> snapshots, HashSet<AccountSnapshot> stoodAside,
        Func<GameAddon, bool> isInstalled, IReadOnlyList<CharacterChoice> choices)
    {
        ILookup<string, CharacterChoice> lifted = choices.Where(c => c.OptOutLiftedAt is not null).ToLookup(c => c.Name, StringComparer.OrdinalIgnoreCase);
        List<AccountSnapshot> lifting = snapshots.Select(s => s with
        {
            Characters = s.Characters.Select(r =>
            {
                if (r.ListMe) return r;
                bool isLifted = false;
                foreach (CharacterChoice c in lifted[r.Name])
                {
                    // A file saved while its addon stood aside holds no new choice, whatever its time says.
                    if (stoodAside.Contains(s) || s.WrittenAtUtc <= c.OptOutLiftedAt) isLifted |= c.OptOutLiftedAt is not null;
                    else c.OptOutLiftedAt = null; // used since, and still off: the player's word in the game counts again
                }
                return isLifted ? r with { ListMe = true } : r;
            }).ToList()
        }).ToList();
        lifting = CharacterMerge.FillRealmTypesFromServerIds(lifting);

        // What each addon says by itself: its own newest copy of every character.
        var said = GameAddon.All.Select(a =>
        {
            List<AccountSnapshot> own = lifting.Where(s => s.Addon == a).ToList();
            return (Addon: a, Characters: CharacterMerge.Merge(own).ToLookup(r => r.Name, StringComparer.OrdinalIgnoreCase),
                SavedAt: own.SelectMany(s => s.Characters, (s, r) => (r.Name, s.WrittenAtUtc)).ToLookup(x => x.Name, x => x.WrittenAtUtc, StringComparer.OrdinalIgnoreCase));
        }).ToList();

        return lifting.Select(s => s with
        {
            Characters = s.Characters.Select(r =>
            {
                var copies = said.Select(x => (x.Addon, UsedAt: x.SavedAt[r.Name].Max(), Copies: x.Characters[r.Name].Where(o => SameRealm(o, r)).ToList()))
                    .Where(x => x.Copies.Count > 0).ToList();
                var off = copies.Where(x => x.Copies.Any(o => !o.ListMe)).ToList();
                if (off.Count == 0) return r;
                // An addon that is gone, or was used less recently than one that has it on: its switch is out of the player's sight.
                DateTime? onAt = copies.Where(x => x.Copies.All(o => o.ListMe)).Max(x => x.UsedAt);
                bool canLift = off.All(x => !isInstalled(x.Addon) || x.UsedAt < onAt);
                return r with { ListMe = false, OffText = OffText(off.Select(x => x.Addon).ToList(), canLift), CanLiftOff = canLift };
            }).ToList()
        }).ToList();
    }

    private static bool SameRealm(CharacterRecord a, CharacterRecord b) =>
        a.RealmType == AccountSnapshot.UnknownRealmType || b.RealmType == AccountSnapshot.UnknownRealmType
        || string.Equals(a.RealmType, b.RealmType, StringComparison.OrdinalIgnoreCase);

    /// <summary>Why a character is not listed, naming the addon and its switch as the player sees them in the game.</summary>
    public static string OffText(IReadOnlyList<GameAddon> offIn, bool canLift = false)
    {
        string names = string.Join(" and ", offIn.Select(a => a.Name));
        if (canLift) return $"Turned off in {names}. Tick to list again.";
        return offIn.Count == 1 ? $"\"{offIn[0].ListMeSetting}\" is off in {names}" : $"Listing is off in {names}";
    }
}
