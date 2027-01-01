# Releasing the Soulcab Helper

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
   `.sha256`, the release notes and the window picture into `release-out/`. Try
   that build out. With the tag pushed, the same command with `-Draft` then makes the draft release on GitHub from those very files.
   It never publishes.
6. **Website picture.** From the release build, make the picture of the main window for the website:

   ```
   SoulcabHelper.exe --screenshot helper-window.png --soulcab-version <newest Soulcab version>
   ```

   It opens the real main window off screen with made-up sample characters only (it never reads the game folder, the
   settings or the send log), draws it at 100% scale, saves the PNG and exits. Convert it to WebP, 960 px wide with the same
   aspect, and open a pull request on the Soulcab repository (gnummers/soulcab) replacing `soulcab-site/assets/img/soulcab-helper.webp` (and the picture's
   `width`/`height` in `soulcab-site/pages/helper.html` when they change). Look at the picture before the PR: sample names only,
   nothing cut off. `ci.ps1 release` also renders the picture, as `release-out/helper-window.png`.
7. **Release PR and draft release.** Open the release PR (not merged until the maintainer says the release goes out). The draft
   GitHub release is the one that `-Draft` made in step 5, with the zip and its `.sha256`; make no second one. The MSIX package is only
   checked, not released: it is unsigned, and Soulcab has no Store account. Publishing and the "latest version" change for the
   list service (`HELPER_LATEST`, after publishing) are the maintainer's.
8. **Website and update notice.** After the release is public, deploy the Helper page to **https://soulcab.online/helper/** and check its
   downloads there. `soulcab.online` is the website's address and has the same A record as `soulcab.muthur.us.in`, which only forwards
   to it. Only then set `HELPER_LATEST` in `service/wrangler.soulcab.toml` and deploy the service, so that the update notice never
   opens a missing page. `helper.soulcab.online` is the list service on Cloudflare, not the website, and has its own DNS records.
