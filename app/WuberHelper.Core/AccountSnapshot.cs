using System.Text.RegularExpressions;

namespace WuberHelper.Core;

public static partial class NameValidator
{
    [GeneratedRegex(@"\A\p{L}[\p{L}'-]* \p{L}[\p{L}'-]*\z")]
    private static partial Regex NamePattern();

    public static bool IsValidName(string? name) =>
        !string.IsNullOrEmpty(name) && name.Length <= 40 && NamePattern().IsMatch(name);
}

/// <summary>
/// One character as a saved file has it. <paramref name="Faction"/> ("H" or "A") and <paramref name="ServerId"/> (the
/// server id of the character's GUID) are there when Wuber saved them; null when it did not (an older Wuber, a
/// character with no side yet).
/// </summary>
public sealed record CharacterRecord(string Name, string RealmType, bool ListMe, bool WasDriver, bool IsCrew = false, string? Faction = null, long? ServerId = null)
{
    /// <summary>Why <see cref="ListMe"/> is off, for the windows; null when it is on or nobody worked it out.</summary>
    public string? OffText { get; init; }
    /// <summary>The player may tick it in the Helper all the same: the addon that has it off is not the one in use.</summary>
    public bool CanLiftOff { get; init; }
}

public sealed record DriverSighting(string Name, long At, string RealmType, bool Unlisted);

/// <summary>A message the player typed in Wuber's "Send feedback" box.</summary>
public sealed record FeedbackMessage(string Id, long At, string Ver, string Text);

public static partial class FeedbackRules
{
    public const int MaxTextLength = 500, MaxRememberedIds = 50;

    [GeneratedRegex(@"\A[0-9]{1,20}-[0-9]{1,20}\z")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"\A(?=.{1,20}\z)[0-9]+(\.[0-9]+)*\z")]
    private static partial Regex VersionPattern();

    public static bool IsValidId(string? id) => id is not null && IdPattern().IsMatch(id);
    public static bool IsValidVersion(string? ver) => ver is not null && VersionPattern().IsMatch(ver);
    public static bool IsValidText(string? text) => !string.IsNullOrWhiteSpace(text) && text.EnumerateRunes().Count() <= MaxTextLength;
}

public sealed record AccountSnapshot(
    string AccountName,
    string? AccountRuleset,
    IReadOnlyList<CharacterRecord> Characters,
    IReadOnlyList<DriverSighting> Sightings,
    IReadOnlyList<FeedbackMessage>? Feedback = null)
{
    public IReadOnlyList<FeedbackMessage> Feedback { get; init; } = Feedback ?? Array.Empty<FeedbackMessage>();
    /// <summary>When the saved file this was read from was last written (UTC); null when not known.</summary>
    public DateTime? WrittenAtUtc { get; init; }
    /// <summary>The addon that saved the file; null when not known.</summary>
    public GameAddon? Addon { get; init; }
    /// <summary>Snapshots with the same number come from one account folder (a count, never its name); null when not known.</summary>
    public int? FolderNumber { get; init; }
    public IReadOnlyList<ChannelWorld> Channels { get; init; } = Array.Empty<ChannelWorld>();
    public const string UnknownRealmType = "unknown";
}

public sealed record SavedFileReadResult(bool Success, AccountSnapshot? Snapshot, string? Error)
{
    public static SavedFileReadResult Ok(AccountSnapshot snapshot) => new(true, snapshot, null);
    public static SavedFileReadResult Fail(string error) => new(false, null, error);
}
