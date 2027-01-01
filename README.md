# Wuber Helper

Wuber Helper is an optional companion app and list service for the Wuber World of Warcraft addon that lets players add their characters to the shared Wuber list, remove them at any time, and fetch the current list for their realm type and faction. Licensed under GPL-3.0.

## Checks

There are no GitHub Actions in this repository. The checks and the release build are one script, run on your own Windows PC:

    powershell -ExecutionPolicy Bypass -File ci.ps1

The top of [ci.ps1](ci.ps1) lists its commands and what it needs. How a release is made: [RELEASE.md](RELEASE.md).
