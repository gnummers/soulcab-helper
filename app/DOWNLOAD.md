# Download the Soulcab Helper

The Soulcab Helper is a small open-source Windows tray app for the Soulcab World of Warcraft addon. It works with Wuber too, the addon Soulcab is made from. It fetches the shared list of characters for your realm type and faction into a data file in `Interface/AddOns/WuberHelper/`, and reads the addon's saved file after you log out or `/reload`. It never touches the running game, and needs no account and no login.

## How to install

1. Download the zip from the release page.
2. Unzip it anywhere and run `SoulcabHelper.exe`. When Windows warns, choose **More info**, then **Run anyway**.
   Windows warns because the app is not code-signed. You can [check the download first](#windows-will-warn-check-the-download-first).
3. It finds your game folder. Tick your characters and press **Join the Soulcab list**.

## What it reads, and what never leaves your PC

The Helper reads `WTF/Account/<account>/SavedVariables/Wuber.lua`, and `Soulcab.lua` beside it, as plain text (never executed) and picks out only your character entries, and sightings of drivers already on the list.

It never sends your account folder name, file paths, gold, rides, notes, blocks, favourites, chat, feedback you typed in the game, or anything from any other addon.

## What it sends

1. **Your ticked characters:** character name, realm type, faction, and role (`driver`, `rider`, or `clicker`).
2. **Your unticked characters:** character name, realm type, and faction, only so the list can take them off.
3. **Drivers your addon heard who are already on the list:** character name, realm type, faction, when they were heard open, and place.
4. **A random install number** created once on your PC, used to tell installs apart, enforce daily limits, and remove everything your install added.
5. **Which Wuber chat channels worked**, for the realm type and faction of your listed characters. The Helper also shares which Wuber chat channels were working for your realm type and faction, so other players join the right one. It sends channel names only, never your characters or chats.
6. **Which realm type each game server is:** for your saved characters that have a realm type, the game's server number and that realm type. Never the character's name. Once three or more installs agree, the server number and realm type go into a public table that helps Wuber 2.9.0 and later tell your realm type by itself.

## What anyone can see vs what the service keeps privately

- **Public (anyone can read the list files):** character name, role, when last heard open, and place, per realm type and faction. For each realm type and faction also the name of the Wuber chat channel that works and the names of those that do not. A table of game server numbers and their realm types, made from what three or more installs agree on.
- **Kept privately by the service:** the day each name was last confirmed, your install number scrambled with a salted hash (never the raw number itself), removals, and daily send counts per scrambled install number. Which channel names each install last reported, for 7 days. Which realm type each install last gave for each server number, for 60 days. Network addresses only scrambled the same way, to limit how often one can send; they are deleted after the day ends.

## Soulcab's list and Wuber's list

This Helper uses Soulcab's own list at `helper.soulcab.online`. It is a different list from the one the original Wuber Helper uses, with a different maintainer, and the two share no names. So you choose again which characters to list. Names you put on Wuber's list stay there until you take them off with the original Helper or on [Wuber's website](https://wuber.io/privacy/helper/), or until no Helper has confirmed them for 30 days.

Both can be installed, but only one of them runs at a time, because they write the same data file for the game. If the original one is running, this one says so and closes. Quit the original one and turn off its **Start with Windows**, then open this one. Each has its own **Start with Windows**.

## How long a change takes

- A change is on the list within about a minute. Your Helper checks for changes when World of Warcraft starts, then every 15 minutes while it runs, and every three hours while it is closed (it looks at the names of running programs only to see whether the game is open). The game loads them at your next login or `/reload`.
- If a quick update is ever missed, the list is rebuilt anyway within **15 minutes**.
- Copies already packaged inside addon downloads stay until the next addon release.
- Any character not confirmed by a Helper for **30 days** is removed automatically.
- A character marked **"Taken off on soulcab.online"** stays off until you tick it again in your own Helper.

## How to leave (four ways)

1. Untick the character in the Helper, or press **Take all my names off**.
2. Turn off **List me** in Wuber, or **Let others pass on my name** in Soulcab, inside the game. Off in either one is enough.
3. Use **Take me off** at [soulcab.online/remove-my-name](https://soulcab.online/remove-my-name/).
4. Uninstall the Helper or stop using it (names not confirmed for 30 days are removed automatically).

## Windows will warn: check the download first

The app is not code-signed (see [CODE_SIGNING.md](../CODE_SIGNING.md)), so Windows SmartScreen shows a warning when you run it. Before clicking **More info** and **Run anyway**, check the zip's SHA-256 checksum in PowerShell and compare it with the `.sha256` file on this release page:

```powershell
Get-FileHash SoulcabHelper-<version>.zip -Algorithm SHA256
```

Source code: [github.com/gnummers/soulcab-helper](https://github.com/gnummers/soulcab-helper). The Soulcab Helper is made from the [Wuber Helper](https://github.com/WuberAddon/wuber-helper) by the Wuber authors, under the same GPL-3.0 licence.
