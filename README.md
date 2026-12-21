# SolWatch

Made by Irumii with love and care <3

SolWatch is a Windows companion for Sol's RNG on Roblox. It watches local Roblox logs for recognized biome changes and can alert you to selected rare biomes. It also uses Windows OCR to look for Rin and Jester notices in the visible Roblox chat.

## Features
- Alerts for NULL, GLITCHED, DREAMSPACE, CYBERSPACE, SINGULARITY and THE RADIANT FOREST.
- Recent rare spawns and biome history, plus scene previews for Show, Odo, Vivarium, Monstruo and Usseewa.
- Alarm sound, motion and start-at-Windows-sign-in options, with pause and hide-to-tray controls.
- Alert windows show an estimated time remaining.
- Biome cards show artwork, SolWatch's estimated duration, alert setting and local history for each rare biome.

## Download and use
1. Download `SolWatch-Windows.zip` from [Releases](https://github.com/irumii727/SolWatch/releases).
2. Extract the entire ZIP and keep the `Artwork` folder beside `SolWatch.exe`. Run the executable on Windows while playing Sol's RNG.
3. Enable the biome and merchant switches you want. For merchant detection, keep Roblox chat visible. Use Scenes to preview artwork and Biome history to review detected changes.

The v0.1.0 release is an earlier snapshot; the `main` branch includes later title and credit updates.

## Detection and local data
Biome detection depends on Roblox Rich Presence data in local logs. Merchant detection depends on visible chat and OCR, so hidden or faded chat, recognition errors or game changes can cause missed notices. Timers are estimates.

Ordinary biome changes are recorded quietly. After an enabled rare-biome alert, alerts for the same biome are suppressed for 60 seconds; other rare biomes can still alert. Detection and history continue, so a genuinely new occurrence of the same biome within that window is also silent. The cooldown resets when SolWatch restarts.

Settings and recognized biome timestamps are stored in `%LOCALAPPDATA%\Irumii\SolWatch`. Enabling start at Windows sign-in adds a current-user startup entry.

## Build from source
Building requires Windows, the .NET Framework 4 compiler and a Windows 10 or 11 SDK. From PowerShell in the repository root, run `.\Build.ps1` to build `SolWatch.exe`, or `.\Build.ps1 -Test` to build and run the checks.

The script may be restricted by your PowerShell execution policy. Keep `Artwork` beside the built executable for the concert images.

## License
See [LICENSE](LICENSE) for the MIT license. Included third-party artwork may be subject to its respective owners' rights.