# DayZ Mod Classic Patcher

A small Windows program that applies the usual fixes for Arma 2 DayZ Mod.

You still install the games yourself in Steam:

- Arma 2 (app 33910)
- Arma 2: Operation Arrowhead (app 33930)
- Arma 2: DayZ Mod (app 224580, free)

Then run `DayZModClassicPatcher.exe` and press **Patch**. Press **Play** when the checklist is clear. The first time, Play opens Arma 2, then Operation Arrowhead. Reach the main menu, close the game, and press Play again.

## What Patch does

- Links Steam's `Arma 2 Operation Arrowhead 224580` folder to the real Operation Arrowhead install, so Steam can find `ArmA2OA_BE.exe`. If the DayZ folder already has its own copy of the game, that copy is left alone. If linking is not possible, the game files are copied.
- Writes `steam_appid.txt` as `224580` so the client joins DayZ servers instead of dropping with Session lost. A previous file is saved as `steam_appid.txt.bak`.
- Copies `steam_api.dll` into the folder Steam launches when that folder does not already have it. That is the 32-bit library the game uses. It then loads Steam's own `steamclient.dll`. An official install does not contain `steam32.dll`, and the patcher does not download one.
- Play waits until Steam has published the path to its 32-bit `steamclient.dll`. If that entry is missing or points at a file that is not there, Patch points it at the `steamclient.dll` next to `steam.exe`.
- Points the Arma 2 and Operation Arrowhead registry entries at the local folders, and launches with Arma 2 on the mod line, so Chernarus loads.
- Moves the old corepatch files Bohemia names for the "You were kicked off the game" error into `dayzmod-patcher-backup`. A root `AddOns` folder inside Operation Arrowhead is moved there too. The real addons stay in the Arma 2 folder and in `Expansion\Addons`.
- Installs Visual C++ 2010 x86 and Visual C++ 2015-2022 x86 when they are missing.
- On Windows 11 24H2 and later, downloads Bohemia's [Windows 11 BattlEye fix](https://community.bistudio.com/wikidata/external-data/arma2oa/arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z) and replaces `ArmA2OA_BE.exe` plus the BattlEye folder. That is the "Windows cannot access the specified device, path, or file" error. The previous executable is saved beside the new one. A copy of the archive already next to the program or in Downloads is used instead of downloading again.
- Adds a **DayZ Mod** shortcut on the desktop. On a PC with at least 4 GB of memory, Play and that shortcut pass `-maxMem=2047`. That is the highest value this 32-bit engine accepts. Without it, the game picks somewhere from 512 MB to 1536 MB on its own.

The game executable itself is not modified. Patch does not ask Steam to run as administrator.

The first menu after the BattlEye fix can stay black for a few minutes. Leave that window open.

## Build

.NET Framework 4.7.2. The program asks for administrator rights because the Steam library is often under Program Files and the registry entries require it.

```
msbuild DayZModClassicPatcher.sln /t:Build /p:Configuration=Release
```
