# DayZ Mod Classic Patcher

A small Windows program that applies the usual fixes for Arma 2 DayZ Mod and DayZ Epoch. Download [DayZModClassicPatcher.exe](https://github.com/Darth9292/DayZMod-Classic-Patcher/releases/latest).

The Epoch pack this program installs is [DayZ Epoch DGO Edition](https://github.com/Darth9292/DayZ-Epoch-DGO-Edition). **DGO Epoch** downloads the signed 1.0.7.3 files from that repository. A dedicated server for that pack is started from [WindowsGSM DGO Edition](https://github.com/Darth9292/WindowsGSM-DGO-Edition). Cursor, OpenAI Codex, or another MCP client can manage that WindowsGSM install. AI agents should read `AI-MCP.md` in that repository, or call `read_guide`.

You still install the games yourself in Steam:

- Arma 2 (app 33910)
- Arma 2: Operation Arrowhead (app 33930)
- Arma 2: DayZ Mod (app 224580, free)

Then run `DayZModClassicPatcher.exe`. Keep that program. Each time it opens, it checks the latest release and installs a newer copy by itself. Later fixes arrive there. If the program is deleted, the next fix has to be downloaded by hand.

**Play DayZ** applies the DayZ Mod fixes and joins DayZ Mod servers. **DGO Epoch** installs the DayZ Epoch 1.0.7.1 client, then replaces `dayz_code.pbo` and `mod.cpp` with the signed DGO Edition 1.0.7.3 pack. **Play Epoch** joins Epoch servers with the DGO pack. The first time, either play button opens Arma 2, then Operation Arrowhead. Reach the main menu, close the game, and press the same button again.

## What DGO Epoch does

- Links Steam's `Arma 2 Operation Arrowhead 224580` folder to the real Operation Arrowhead install, so Steam can find `ArmA2OA_BE.exe`. Play DayZ does the same link. If the DayZ folder already has its own copy of the game, that copy is left alone. If linking is not possible, the game files are copied.
- Writes `steam_appid.txt` as `224580` so a DayZ Mod launch joins DayZ servers instead of dropping with Session lost. A previous file is saved as `steam_appid.txt.bak`. The DayZ Epoch shortcut writes `33930` when it starts, which is the app id Epoch uses.
- Copies `steam_api.dll` into the folder Steam launches when that folder does not already have it. That is the 32-bit library the game uses. It then loads Steam's own `steamclient.dll`. An official install does not contain `steam32.dll`, and the patcher does not download one.
- Play waits until Steam has published the path to its 32-bit `steamclient.dll`. If that entry is missing or points at a file that is not there, Patch points it at the `steamclient.dll` next to `steam.exe`.
- Points the Arma 2 and Operation Arrowhead registry entries at the local folders, and launches with Arma 2 on the mod line, so Chernarus loads.
- Moves the old corepatch files Bohemia names for the "You were kicked off the game" error into `dayzmod-patcher-backup`. A root `AddOns` folder inside Operation Arrowhead is moved there too. The real addons stay in the Arma 2 folder and in `Expansion\Addons`. Play Epoch, DGO Epoch, and the DayZ Epoch shortcut put CorePatch back before Epoch starts, because Epoch servers load it and Epoch weapons, vehicles, and ATVs use those classes and models. Play DayZ and the DayZ Mod shortcut move it aside again. Play DayZ stops if CorePatch is still in the game, and it does not move those files while Arma 2 is open. Play Epoch stops if CorePatch or its signature files are still missing.
- Installs Visual C++ 2010 x86 and Visual C++ 2015-2022 x86 when they are missing.
- On Windows 11 24H2 and later, installs Bohemia's Windows 11 BattlEye launcher and BattlEye folder. That is the "Windows cannot access the specified device, path, or file" error. The fix is included with the patcher because the wiki download asks programs to pass a browser check. The previous launcher is saved as `ArmA2OA_BE.exe.before-win11-fix`. A newer archive placed next to the program is used instead of the included copy.
- Downloads the official DayZ Epoch 1.0.7.1 client, about 4.3 GB, and installs `@DayZ_Epoch` next to the game. That pack includes the weapons and vehicles an Epoch server requires. The official client archive does not contain `DayZEpoch1071.bikey`, so DGO Epoch copies that public key into `Keys`. DGO Epoch then replaces `dayz_code.pbo` and `mod.cpp` with the signed 1.0.7.3 pack from [DayZ Epoch DGO Edition](https://github.com/Darth9292/DayZ-Epoch-DGO-Edition).
- Adds a **DayZ Mod** shortcut and a **DayZ Epoch** shortcut on the desktop. DayZ Mod loads `@DayZ` and lists DayZ Mod servers. DayZ Epoch loads `@DayZ_Epoch` and lists Epoch servers. On a PC with at least 4 GB of memory, both pass `-maxMem=2047`. That is the highest value this 32-bit engine accepts. Without it, the game picks somewhere from 512 MB to 1536 MB on its own.

The game executable itself is not modified. Patch does not ask Steam to run as administrator.

The first menu after the BattlEye fix can stay black for a few minutes. Leave that window open.

## Build

.NET Framework 4.7.2. The program asks for administrator rights because the Steam library is often under Program Files and the registry entries require it.

```
msbuild DayZModClassicPatcher.sln /t:Build /p:Configuration=Release
```
