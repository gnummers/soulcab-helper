# Soulcab Helper — Microsoft Store Listing Draft

Not in the Store. The package name and publisher in `msix/AppxManifest.xml` are placeholders until Soulcab has its own Store account.

## Short description
Open-source companion tray app for the Soulcab World of Warcraft addon. Syncs the shared rider and driver list into your addon data folder.

## Description
Soulcab Helper is a lightweight, open-source Windows tray app for the Soulcab World of Warcraft addon. It works with Wuber too, the addon Soulcab is made from. It is made from the Wuber Helper by the Wuber authors. It fetches the shared list of characters for your realm type and faction into a data file inside Interface/AddOns/WuberHelper, and reads the addon's saved file after you log out or /reload. It never touches the running game, and needs no account and no login.

### How it works
1. Open Soulcab Helper and let it find your World of Warcraft folder.
2. Tick the characters you want to list, pick their realm type and side if asked, and select **Join the Soulcab list**.
3. The app updates your local addon data file automatically in the background.

### What it reads and sends
Soulcab Helper reads `WTF/Account/<account>/SavedVariables/Wuber.lua`, and `Soulcab.lua` beside it, as plain text (never executed). It never sends your account folder name, file paths, gold, rides, notes, blocks, favourites, chat, feedback you typed in the game, or anything from any other addon.

Only six things are sent:
1. **Your ticked characters:** character name, realm type, faction, and role (`driver`, `rider`, or `clicker`).
2. **Your unticked characters:** character name, realm type, and faction, only so the list can take them off.
3. **Drivers your addon heard who are already on the list:** character name, realm type, faction, when they were heard open, and place.
4. **A random install number** created once on your PC, used to tell installs apart, enforce daily limits, and remove everything your install added.
5. **Which Wuber chat channels worked**, for the realm type and faction of your listed characters. The Helper also shares which Wuber chat channels were working for your realm type and faction, so other players join the right one. It sends channel names only, never your characters or chats.
6. **Which realm type each game server is:** for your saved characters that have a realm type, the game's server number and that realm type. Never the character's name. Once three or more installs agree, the server number and realm type go into a public table that helps Wuber 2.9.0 and later tell your realm type by itself.

### Public vs private data
- **Public list files:** character name, role, when last heard open, and place, per realm type and faction. For each realm type and faction also the name of the Wuber chat channel that works and the names of those that do not. A table of game server numbers and their realm types, made from what three or more installs agree on.
- **Kept privately by the service:** the day each name was last confirmed, your install number scrambled with a salted hash (never the raw number itself), removals, and daily send counts per scrambled install number. Which channel names each install last reported, for 7 days. Which realm type each install last gave for each server number, for 60 days. Network addresses only scrambled the same way, to limit how often one can send; they are deleted after the day ends.

### Timing and leaving
- A change is on the list within about a minute. Your Helper checks for changes when World of Warcraft starts, then every 15 minutes while it runs, and every three hours while it is closed (it looks at the names of running programs only to see whether the game is open). The game loads them at your next login or `/reload`.
- If a quick update is ever missed, the list is rebuilt anyway within **15 minutes**.
- Any character not confirmed by a Helper for **30 days** is removed automatically.
- You can leave at any time by unticking characters, selecting **Take all my names off**, turning off **List me** in Wuber or **Let others pass on my name** in Soulcab inside the game, or using **Take me off** on the website.

## What's new in this version
- The first Soulcab Helper, with its own name, look and list.
- RP-PvP characters can join the list, in the EU and the US. Pick **EU-RPPvP** or **US-RPPvP** as the realm type.

## Links
- **Privacy policy URL:** https://soulcab.online/remove-my-name/
- **Website:** https://soulcab.online/
- **Source code:** https://github.com/gnummers/soulcab-helper
