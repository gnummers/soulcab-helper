<#
ci.ps1: the CI of this repository, run on your own Windows PC. It replaces the GitHub Actions workflows.

  powershell -ExecutionPolicy Bypass -File ci.ps1                     every check: the service and the app
  powershell -ExecutionPolicy Bypass -File ci.ps1 -Changed            only the parts that differ from origin/main
  powershell -ExecutionPolicy Bypass -File ci.ps1 service             the list service's tests (Node 22)
  powershell -ExecutionPolicy Bypass -File ci.ps1 app                 the app: tests, the single-file exe, its --version, its picture, the MSIX package
  powershell -ExecutionPolicy Bypass -File ci.ps1 release -Tag v1.2.3           build everything a release needs into release-out\
  powershell -ExecutionPolicy Bypass -File ci.ps1 release -Tag v1.2.3 -Draft    the same, then make the DRAFT release on GitHub

Needs: Node 22 or newer (service), the .NET 10 SDK (app), makeappx from the Windows SDK (MSIX package; -SkipMsix leaves it out of
"app"), and for -Draft the GitHub command line tool gh, signed in. Works in Windows PowerShell 5.1 and PowerShell 7.
"release" builds the tagged commit in a clean worktree, never your working folder. It never publishes: a draft is only seen by you.
It runs the code and tests of your working folder AS YOU: they could read your files and your gh login. Before you check a branch that
somebody else wrote, read its changes first.
Exit 0: all passed. Exit 1: something failed (the last line says what).
#>
param(
    [Parameter(Position = 0)][ValidateSet('all', 'service', 'app', 'release')][string]$What = 'all',
    [string]$Tag = '',
    [switch]$Draft,
    [switch]$Changed,
    [switch]$SkipMsix
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Say([string]$text) { Write-Host "ci: $text" }

# Runs a program and stops when it fails (PowerShell itself goes on after a red exit code).
function Invoke-Checked([string]$program, [string[]]$arguments) {
    if (-not (Get-Command $program -ErrorAction SilentlyContinue)) { throw "$program is not installed or not on the PATH" }
    & $program @arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$program $($arguments[0]) $($arguments[1]) failed (exit $LASTEXITCODE)" }
}

function Get-ProjectVersion([string]$tree) {
    $xml = [xml](Get-Content -LiteralPath (Join-Path $tree 'app/WuberHelper/WuberHelper.csproj'))
    ($xml.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1).Trim()
}

function Test-Service([string]$tree) {
    Say 'service: tests'
    Push-Location (Join-Path $tree 'service')
    try { Invoke-Checked 'node' @('--test') } finally { Pop-Location }
}

# Tests, publishes and tries out the app; the exe ends up in $out/publish.
function Build-App([string]$tree, [string]$out, [string]$version, [switch]$NoMsix) {
    # app/global.json pins the SDK, and dotnet looks for it from the current folder up
    Push-Location (Join-Path $tree 'app')
    try {
        Say 'app: tests'
        Invoke-Checked 'dotnet' @('test', 'WuberHelper.sln')

        Say "app: single-file executable $version"
        $publish = Join-Path $out 'publish'
        Invoke-Checked 'dotnet' @('publish', 'WuberHelper/WuberHelper.csproj', '-c', 'Release', '-r', 'win-x64', '--self-contained',
            '-p:PublishSingleFile=true', '-p:EnableCompressionInSingleFile=true', "-p:Version=$version", '-o', $publish)
    } finally { Pop-Location }

    $exe = Join-Path $publish 'WuberHelper.exe'
    if (-not (Test-Path -LiteralPath $exe)) { throw "Missing published exe at $exe" }
    $actual = (& $exe --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $actual -ne $version) { throw "--version: expected '$version', got '$actual' (exit $LASTEXITCODE)" }

    # The picture for the website (sample data only): it also proves that the window draws.
    Say 'app: picture of the main window'
    $png = Join-Path $out 'helper-window.png'
    $p = Start-Process -FilePath $exe -ArgumentList '--screenshot', "`"$png`"" -Wait -PassThru -NoNewWindow
    if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $png)) { throw "--screenshot failed (exit $($p.ExitCode))" }

    if ($NoMsix) { Say 'app: MSIX package left out (-SkipMsix)'; return }
    Say 'app: unsigned MSIX package'
    & (Join-Path $tree 'app/msix/build-msix.ps1') -Version $version -PublishDir $publish -OutDir (Join-Path $out 'msix') -MakeUpload | Out-Host
}

function New-EmptyFolder([string]$path) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    New-Item -ItemType Directory -Path $path | Out-Null
}

function Test-App {
    $out = Join-Path ([System.IO.Path]::GetTempPath()) 'wuber-helper-ci'
    New-EmptyFolder $out
    Build-App $root $out (Get-ProjectVersion $root) -NoMsix:$SkipMsix
    Say "app: the results are in $out"
}

# owner/name of origin; an SSH address may use a name from ~/.ssh/config instead of github.com
function Get-GitHubRepository {
    $origin = (& git remote get-url origin | Out-String).Trim()
    if ($origin -match '^https?://([^@/]+@)?(www\.)?github\.com/([^/]+/[^/]+?)(\.git)?/?$') { return $Matches[3] }
    if ($origin -match '^(ssh://)?([^@/]+@)?([^/:@]+)(:\d+/|[:/])([^/:]+/[^/:]+?)(\.git)?/?$') {
        $name = $Matches[3]
        $repo = $Matches[5]
        if ($name -notin @('github.com', 'ssh.github.com') -and $name -notlike '-*' -and (Get-Command ssh -ErrorAction SilentlyContinue)) {
            $line = @(& ssh -G $name) -match '^hostname ' | Select-Object -First 1
            if ($line) { $name = ($line -split ' ')[1] }
        }
        if ($name -in @('github.com', 'ssh.github.com')) { return $repo }
    }
    throw "origin ($origin) is not a GitHub repository"
}

function New-Release {
    if ($Tag -notmatch '^v(\d+\.\d+\.\d+)$') { throw "-Tag must look like v1.2.3 (got '$Tag')" }
    $version = $Matches[1]
    Push-Location $root
    try {
        $commit = (& git rev-parse --verify --quiet "refs/tags/$Tag^{commit}" | Out-String).Trim()
        if (-not $commit) { throw "there is no tag $Tag here: make it first (git tag $Tag), or fetch it (git fetch --tags)" }
        if ($Draft) {
            $repo = Get-GitHubRepository
            # gh would otherwise make a missing tag itself, from whatever is on the default branch
            $there = @(& git ls-remote origin "refs/tags/$Tag" "refs/tags/$Tag^{}") | ForEach-Object { ($_ -split '\s+')[0] }
            if ($there -notcontains $commit) { throw "origin does not have the tag $Tag at $($commit.Substring(0, 9)): push it first (git push origin $Tag)" }
        }

        $out = Join-Path $root 'release-out'
        New-EmptyFolder $out
        $tree = Join-Path ([System.IO.Path]::GetTempPath()) ('wuber-helper-' + [Guid]::NewGuid().ToString('N'))
        Invoke-Checked 'git' @('worktree', 'add', '--quiet', '--detach', $tree, $commit)
        try {
            Build-App $tree $out $version

            Say 'release: zip, checksum and notes'
            $zipName = "WuberHelper-$version.zip"
            $zip = Join-Path $out $zipName
            $stage = Join-Path $out 'stage'
            New-EmptyFolder $stage
            Copy-Item -LiteralPath (Join-Path $out 'publish/WuberHelper.exe') -Destination $stage
            Copy-Item -LiteralPath (Join-Path $tree 'LICENSE') -Destination $stage
            Copy-Item -LiteralPath (Join-Path $tree 'app/README.txt') -Destination $stage
            Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
            $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
            [System.IO.File]::WriteAllText("$zip.sha256", "$hash  $zipName`n", $utf8NoBom)

            $notes = [System.IO.File]::ReadAllText((Join-Path $tree 'app/RELEASE-NOTES.md')).Replace('{{VERSION}}', $version)
            if ($notes.Contains('{{')) { throw 'Unfilled template placeholder remaining in release notes.' }
            $notesPath = Join-Path $out 'release-notes.md'
            [System.IO.File]::WriteAllText($notesPath, $notes, $utf8NoBom)
        } finally {
            & git worktree remove --force $tree
        }

        if (-not $Draft) { Say "release: built $version from $($commit.Substring(0, 9)) into $out; nothing is on GitHub (-Draft makes the draft)"; return }
        Say "release: draft $Tag on $repo"
        Invoke-Checked 'gh' @('release', 'create', $Tag, $zip, "$zip.sha256", (Join-Path $out "msix/WuberHelper-$version-x64.msixupload"),
            (Join-Path $out "msix/WuberHelper-$version-x64.msix"), '--repo', $repo, '--verify-tag', '--draft',
            '--title', "Wuber Helper $version", '--notes-file', $notesPath)
    } finally { Pop-Location }
}

# Which parts differ from origin/main: committed, uncommitted or new files.
function Get-ChangedParts {
    Push-Location $root
    try {
        $base = (& git merge-base origin/main HEAD | Out-String).Trim()
        if (-not $base) { throw 'cannot compare with origin/main: git fetch origin main' }
        $files = @(& git diff --name-only --no-renames $base) + @(& git ls-files --others --exclude-standard)
    } finally { Pop-Location }
    if ($files -match '^ci\.ps1$') { return @('service', 'app') }
    $parts = @()
    if ($files -match '^service/') { $parts += 'service' }
    if ($files -match '^app/') { $parts += 'app' }
    return $parts
}

$began = Get-Date
try {
    if ($What -eq 'release') {
        New-Release
    } else {
        $parts = @($What)
        if ($What -eq 'all') { $parts = @('service', 'app') }
        if ($Changed) {
            $differs = @(Get-ChangedParts)
            $parts = @($parts | Where-Object { $differs -contains $_ })
            if (-not $parts) { Say 'nothing to check: neither the app nor the service differs from origin/main' }
        }
        if ($parts -contains 'service') { Test-Service $root }
        if ($parts -contains 'app') { Test-App }
    }
    Say ('PASS in {0:n0} s' -f ((Get-Date) - $began).TotalSeconds)
    exit 0
} catch {
    Say "FAIL: $($_.Exception.Message)"
    exit 1
}
