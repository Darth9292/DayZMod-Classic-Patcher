# DayZ Mod Classic Patcher

A small Windows program that applies the usual fixes for Arma 2 DayZ Mod and DayZ Epoch.

You still install the games yourself in Steam:

- Arma 2 (app 33910)
- Arma 2: Operation Arrowhead (app 33930)
- Arma 2: DayZ Mod (app 224580, free)

Then run `DayZModClassicPatcher.exe`. Keep that program. Each time it opens, it checks the latest release and installs a newer copy by itself. Later fixes arrive there. If the program is deleted, the next fix has to be downloaded by hand.

**Stock Epoch** installs the official DayZ Epoch 1.0.7.1 client, which a normal Epoch server accepts. **DGO Epoch** installs that client, then replaces `dayz_code.pbo` with the signed DGO Edition pack. A normal Epoch server rejects the DGO file. Press the other button to switch. **Play DayZ** joins DayZ Mod servers. **Play Epoch** joins Epoch servers with whichever pack is installed. The first time, either play button opens Arma 2, then Operation Arrowhead. Reach the main menu, close the game, and press the same button again.

## What either Epoch button does

- Links Steam's `Arma 2 Operation Arrowhead 224580` folder to the real Operation Arrowhead install, so Steam can find `ArmA2OA_BE.exe`. If the DayZ folder already has its own copy of the game, that copy is left alone. If linking is not possible, the game files are copied.
- Writes `steam_appid.txt` as `224580` so a DayZ Mod launch joins DayZ servers instead of dropping with Session lost. A previous file is saved as `steam_appid.txt.bak`. The DayZ Epoch shortcut writes `33930` when it starts, which is the app id Epoch uses.
- Copies `steam_api.dll` into the folder Steam launches when that folder does not already have it. That is the 32-bit library the game uses. It then loads Steam's own `steamclient.dll`. An official install does not contain `steam32.dll`, and the patcher does not download one.
- Play waits until Steam has published the path to its 32-bit `steamclient.dll`. If that entry is missing or points at a file that is not there, Patch points it at the `steamclient.dll` next to `steam.exe`.
- Points the Arma 2 and Operation Arrowhead registry entries at the local folders, and launches with Arma 2 on the mod line, so Chernarus loads.
- Moves the old corepatch files Bohemia names for the "You were kicked off the game" error into `dayzmod-patcher-backup`. A root `AddOns` folder inside Operation Arrowhead is moved there too. The real addons stay in the Arma 2 folder and in `Expansion\Addons`.
- Installs Visual C++ 2010 x86 and Visual C++ 2015-2022 x86 when they are missing.
- On Windows 11 24H2 and later, installs Bohemia's Windows 11 BattlEye launcher and BattlEye folder. That is the "Windows cannot access the specified device, path, or file" error. The fix is included with the patcher because the wiki download asks programs to pass a browser check. The previous launcher is saved as `ArmA2OA_BE.exe.before-win11-fix`. A newer archive placed next to the program is used instead of the included copy.
- Downloads the official DayZ Epoch 1.0.7.1 client, about 4.3 GB, and installs `@DayZ_Epoch` next to the game. That pack includes the weapons and vehicles an Epoch server requires. The signature key is copied into `Keys` when the pack contains it. Stock Epoch leaves `dayz_code.pbo` signed with `DayZEpoch1071`. DGO Epoch replaces that file with the signed pack from DayZ-Epoch-DGO-Edition and saves the official file so Stock Epoch can put it back. If that saved copy is missing, Stock Epoch reads the official file out of the client archive.
- Adds a **DayZ Mod** shortcut and a **DayZ Epoch** shortcut on the desktop. DayZ Mod loads `@DayZ` and lists DayZ Mod servers. DayZ Epoch loads `@DayZ_Epoch` and lists Epoch servers. On a PC with at least 4 GB of memory, both pass `-maxMem=2047`. That is the highest value this 32-bit engine accepts. Without it, the game picks somewhere from 512 MB to 1536 MB on its own.

The game executable itself is not modified. Patch does not ask Steam to run as administrator.

The first menu after the BattlEye fix can stay black for a few minutes. Leave that window open.

## Build

.NET Framework 4.7.2. The program asks for administrator rights because the Steam library is often under Program Files and the registry entries require it.

```
msbuild DayZModClassicPatcher.sln /t:Build /p:Configuration=Release
```
