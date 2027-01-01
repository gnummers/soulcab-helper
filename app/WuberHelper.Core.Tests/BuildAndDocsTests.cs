using System.Text.RegularExpressions;
using Xunit;

namespace WuberHelper.Core.Tests;

public sealed class BuildAndDocsTests
{
    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "app", "WuberHelper.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate repository root containing app/WuberHelper.sln.");
    }

    [Fact]
    public void DownloadMd_ListsFourSentThings_MatchesServiceNumbers_NoInternalText()
    {
        string root = FindRepoRoot();
        string path = Path.Combine(root, "app", "DOWNLOAD.md");
        string serviceReadmePath = Path.Combine(root, "service", "README.md");
        Assert.True(File.Exists(path), $"Missing {path}");
        Assert.True(File.Exists(serviceReadmePath), $"Missing {serviceReadmePath}");
        string text = File.ReadAllText(path);
        string serviceText = File.ReadAllText(serviceReadmePath);

        Assert.Contains("ticked", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unticked", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("already on the list", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("install number", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("15 minutes", text, StringComparison.Ordinal);
        Assert.Contains("within about a minute", text, StringComparison.Ordinal);
        Assert.Contains("30 days", text, StringComparison.Ordinal);
        Assert.Contains("15 minutes", serviceText, StringComparison.Ordinal);
        Assert.Contains("within a few seconds", serviceText, StringComparison.Ordinal);
        Assert.Contains("30 days", serviceText, StringComparison.Ordinal);
        Assert.Contains("Get-FileHash", text, StringComparison.Ordinal);
        // the app is built on the maintainer's PC, so there is no build record on GitHub to check
        Assert.DoesNotContain("attestation", text, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("## How to install", text, StringComparison.Ordinal);
        Assert.Contains("Join the Soulcab list", text, StringComparison.Ordinal);
        Assert.Contains("We are in the process of getting a certificate, so soon the app will not need this step.", text, StringComparison.Ordinal);
        Assert.Contains("we are getting a certificate; see", text, StringComparison.Ordinal);
        Assert.True(
            text.IndexOf("## How to install", StringComparison.Ordinal) < text.IndexOf("## What it reads", StringComparison.Ordinal),
            "## How to install must appear before ## What it reads.");

        Assert.Contains("account folder", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("gold", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rides", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("notes", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("blocks", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("favourites", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("chat", text, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("e-mail", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("IP address", text, StringComparison.OrdinalIgnoreCase);

        Assert.False(Regex.IsMatch(text, @"(?:^|[\s""'`(])[A-Za-z]:[/\\]"), "DOWNLOAD.md must not contain local drive paths.");
        Assert.DoesNotContain("A2d", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PR #", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("job ", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("!", text, StringComparison.Ordinal);
        Assert.False(Regex.IsMatch(text, @"\bfree\b", RegexOptions.IgnoreCase), "DOWNLOAD.md must not call Wuber 'free'.");
    }

    [Fact]
    public void ReleaseScript_BuildsTheTagAndMakesOnlyADraft()
    {
        string path = Path.Combine(FindRepoRoot(), "ci.ps1");
        Assert.True(File.Exists(path), $"Missing {path}");
        string script = File.ReadAllText(path);

        Assert.Contains("refs/tags/$Tag^{commit}", script, StringComparison.Ordinal);
        Assert.Contains("'worktree', 'add'", script, StringComparison.Ordinal);
        Assert.Contains("'publish'", script, StringComparison.Ordinal);
        Assert.Contains("Get-FileHash", script, StringComparison.Ordinal);
        Assert.Contains("'release', 'create'", script, StringComparison.Ordinal);
        Assert.Contains("'--verify-tag', '--draft'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void CodeSigningAndReadmeTxt_HaveExpectedContent()
    {
        string root = FindRepoRoot();
        string signingPath = Path.Combine(root, "CODE_SIGNING.md");
        Assert.True(File.Exists(signingPath), $"Missing {signingPath}");
        Assert.Equal("Not signed yet. When it is, this page will say by whom.", File.ReadAllText(signingPath).Trim());

        string readmePath = Path.Combine(root, "app", "README.txt");
        Assert.True(File.Exists(readmePath), $"Missing {readmePath}");
        string[] lines = File.ReadAllLines(readmePath).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
        Assert.Equal(5, lines.Length);
        string joined = string.Join("\n", lines);
        Assert.Contains("https://soulcab.online/", joined, StringComparison.Ordinal);
        Assert.Contains("GPL-3.0", joined, StringComparison.Ordinal);
        Assert.Contains("https://github.com/gnummers/wuber-helper", joined, StringComparison.Ordinal);
    }

    [Fact]
    public void AppChecks_RunPublishAndVersionSmokeCheck()
    {
        string path = Path.Combine(FindRepoRoot(), "ci.ps1");
        Assert.True(File.Exists(path), $"Missing {path}");
        string script = File.ReadAllText(path);

        Assert.Contains("'test', 'WuberHelper.sln'", script, StringComparison.Ordinal);
        Assert.Contains("-p:PublishSingleFile=true", script, StringComparison.Ordinal);
        Assert.Contains("--version", script, StringComparison.Ordinal);
    }

    [Fact]
    public void NoHardcodedSemverLiteralsInAppSource()
    {
        string root = FindRepoRoot();
        string[] dirs = [Path.Combine(root, "app", "WuberHelper"), Path.Combine(root, "app", "WuberHelper.Core")];
        var hits = new List<string>();
        foreach (string dir in dirs)
        {
            foreach (string file in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                string norm = file.Replace('\\', '/');
                if (norm.Contains("/bin/", StringComparison.OrdinalIgnoreCase) || norm.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                    continue;
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (Regex.IsMatch(lines[i], @"\b\d+\.\d+\.\d+\b"))
                        hits.Add($"{Path.GetRelativePath(root, file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        Assert.True(hits.Count == 0, "Hardcoded x.y.z version literals found:\n" + string.Join("\n", hits));
    }

    [Fact]
    public void ReleaseNotes_TemplateHasVersionPlaceholderAndReleaseScriptFillsIt()
    {
        string root = FindRepoRoot();
        string notesPath = Path.Combine(root, "app", "RELEASE-NOTES.md");
        Assert.True(File.Exists(notesPath), $"Missing {notesPath}");
        string notes = File.ReadAllText(notesPath);

        Assert.Contains("{{VERSION}}", notes, StringComparison.Ordinal);
        Assert.False(Regex.IsMatch(notes, @"(?:^|[\s""'`(])[A-Za-z]:[/\\]"), "RELEASE-NOTES.md must not contain local drive paths.");
        Assert.DoesNotContain("PR #", notes, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("A2k", notes, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("job ", notes, StringComparison.OrdinalIgnoreCase);

        string rendered = notes.Replace("{{VERSION}}", "1.2.3", StringComparison.Ordinal);
        Assert.Contains("WuberHelper-1.2.3.zip", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("{{", rendered, StringComparison.Ordinal);

        string script = File.ReadAllText(Path.Combine(root, "ci.ps1"));
        Assert.Contains("app/RELEASE-NOTES.md", script, StringComparison.Ordinal);
        Assert.Contains("{{VERSION}}", script, StringComparison.Ordinal);
        Assert.Contains("{{", script, StringComparison.Ordinal);
        Assert.DoesNotContain("--notes-file app/DOWNLOAD.md", script, StringComparison.Ordinal);
    }
}
