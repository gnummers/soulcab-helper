# Releasing the Wuber Helper

How a Helper release is made (the steps 1.1.4 and 1.1.5 followed), with the website picture added from 1.1.6.

1. **Release branch.** `release/<x.y.z>` from `origin/main`, with the PRs it carries merged in (merge commits, no force-push).
2. **Version.** Bump it everywhere the last release did: `app/WuberHelper/WuberHelper.csproj` (`<Version>`),
   `app/WuberHelper/app.manifest` (`x.y.z.0`), `app/msix/AppxManifest.xml` (`x.y.z.0`) and the manifest version test in
   `app/WuberHelper.Tests/WindowTests.cs`.
3. **Notes.** Player text in `app/RELEASE-NOTES.md` (and `app/STORE-LISTING.md` / `app/DOWNLOAD.md` when what the app sends
   changes). Plain words, for players only.
4. **Checks.** `powershell -ExecutionPolicy Bypass -File ci.ps1` passes on the release branch: the service's tests, the app's tests
   (SDK 10), the single-file exe, its `--version` and `--screenshot`, and the MSIX package. There are no GitHub Actions; this script
   is the CI (`-Changed` runs only the parts that differ from main).
5. **Build.** Tag the release commit `v<x.y.z>` (the maintainer's), then
   `powershell -ExecutionPolicy Bypass -File ci.ps1 release -Tag v<x.y.z>`. It builds the tag in a clean worktree and puts the zip, its
   `.sha256`, the `.msix` and `.msixupload` for the Store, the release notes and the window picture into `release-out/`. Try
   that build out. With the tag pushed, the same command with `-Draft` then makes the draft release on GitHub from those very files.
   It never publishes.
6. **Website picture.** From the release build, make the picture of the main window for the website:

   ```
   WuberHelper.exe --screenshot helper-window.png --wuber-version <newest Wuber version>
   ```

   It opens the real main window off screen with made-up sample characters only (it never reads the game folder, the
   settings or the send log), draws it at 100% scale, saves the PNG and exits. Convert it to WebP, 960 px wide with the same
   aspect, and open a pull request on the Wuber repository replacing `site/assets/img/helper-window.webp` (and the picture's
   `width`/`height` in `site/pages/helper.html` when they change). Look at the picture before the PR: sample names only,
   nothing cut off. The maintainer's PC has a job tool, `helper-site-shot.py`, that does this whole step, site tests and
   gate included. `ci.ps1 release` also renders the picture, as `release-out/helper-window.png`.
7. **Release PR and draft release.** Open the release PR (not merged until the maintainer says the release goes out). The draft
   GitHub release is the one that `-Draft` made in step 5, with the zip, `.sha256`, `.msix` and `.msixupload`; make no second one. Publishing, the tag, the Store submission and
   the "latest version" change for the list service are the maintainer's.
