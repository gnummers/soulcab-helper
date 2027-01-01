# Soulcab Helper

Soulcab Helper is an optional companion app and list service for the Soulcab World of Warcraft addon that lets players add their characters to the shared Soulcab list, remove them at any time, and fetch the current list for their realm type and faction. Licensed under GPL-3.0.

It is made from the [Wuber Helper](https://github.com/WuberAddon/wuber-helper) by the Wuber authors, and works with the Wuber addon too. The data folder `Interface/AddOns/WuberHelper`, the `WuberHelperData` table and the project names in the code keep the original name, because addons read them.

## Checks

There are no GitHub Actions in this repository. The checks and the release build are one script, run on your own Windows PC:

    powershell -ExecutionPolicy Bypass -File ci.ps1

The top of [ci.ps1](ci.ps1) lists its commands and what it needs. How a release is made: [RELEASE.md](RELEASE.md).
