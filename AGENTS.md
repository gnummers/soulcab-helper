# AGENTS.md: working on the Soulcab Helper

For any coding tool or person working on this repository.

## What it is
Two parts, licensed under GPL-3.0 and made from the [Wuber Helper](https://github.com/WuberAddon/wuber-helper):

| Part | Where | What it does |
|---|---|---|
| The app | `app/` (C#, .NET 10, Windows only) | A tray app. It reads the saved file of Soulcab and Wuber, sends the characters the player ticked, and writes the shared list into the game's addon folder |
| The list service | `service/` (JavaScript, Cloudflare Worker with a D1 database) | Keeps the public lists at helper.soulcab.online |

The addon is in [its own repository](https://github.com/gnummers/wuber) (it will be renamed to `soulcab`), and so is the website, on the branch `claude/soulcab-site`.

## Hard rules
- **Nothing is merged, tagged, released, deployed or sent to anyone without the maintainer's yes** for that step. No pushes to `main` and no force pushes. Never push to `WuberAddon/*`.
- **This repository is public.** No tokens, keys, server addresses, e-mail addresses, home-folder or drive paths, or names of real characters, in files, commits, pull requests or pictures. Secrets of the service live in Cloudflare only.
- **Privacy is the product.** The app sends only what `app/DOWNLOAD.md` lists. A change to what it sends, or to what the service keeps, changes that text in the same pull request and needs the maintainer's yes.
- **Off means off.** A character whose listing is off in Soulcab or in Wuber is never listed, and a file that can't be read never counts as a yes.
- **Names that stay,** because addons read them: the folder `Interface/AddOns/WuberHelper`, the table `WuberHelperData`, and the project names in the code. `Data.lua` keeps its format, because older addons read it too.
- **The app talks to soulcab.online addresses only.** It never uses the original author's server. It never runs or changes the game, and reads the saved files as text.
- **Two deploy files:** `service/wrangler.soulcab.toml` is ours. `service/wrangler.toml` is the original author's: never deploy with it. The commands in `service/DEPLOY.md` are written for the original; add `--config wrangler.soulcab.toml` to each.
- **Player texts** (`app/RELEASE-NOTES.md`, `app/DOWNLOAD.md`, `app/STORE-LISTING.md`, the windows) are for players only, in plain words. Changing them needs the maintainer's yes.

## Checks
There are no GitHub Actions. `ci.ps1` is the check, and its first lines list the commands.

| What | Command | Where |
|---|---|---|
| Everything | `powershell -ExecutionPolicy Bypass -File ci.ps1` | Windows |
| Only what differs from `main` | the same with `-Changed` | Windows |
| The service's tests | `node --test`, in `service/` (Node 22 or newer) | any system |

- The app's tests need Windows and the .NET 10 SDK. If you can't run them, say so in the pull request; don't call the change tested.
- Every fix gets a test that fails before it and passes after. Never weaken, skip or delete a test to get a pass.
- The checks run a branch's code as you. Read somebody else's changes before you run them.
- Tests use made-up names and never send anything to the live service.
- When the temp drive is short of room, set `WUBER_CI_TEMP` to a folder on another one.

What still has to be tried by hand, with a real character and real game files: [docs/TESTING-TODO.md](https://github.com/gnummers/wuber/blob/claude/soulcab/docs/TESTING-TODO.md) in the addon's repository, section 2. What only a real run can prove gets a line there.

## Pull requests and releases
- One topic per branch: `claude/<topic>` or `codex/<topic>`, from `main`. The pull request says what changed, which checks ran, and what is unproven.
- Releases follow [RELEASE.md](RELEASE.md), in its order: the public release first, then the page on soulcab.online, and `HELPER_LATEST` last, so that the update notice never opens a missing page.

## If you are Codex
Codex reads this file by itself only when it is started inside this repository; started elsewhere, open it first. Never add an `AGENTS.override.md` here: Codex would read it instead of this file. Commit under your own name, set for your clone only. On Linux you can run the service's tests, but not the app's.
