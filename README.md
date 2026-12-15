# DayZ Mod Classic Patcher

A small Windows program that applies the usual fixes for Arma 2 DayZ Mod.

You still install the games yourself in Steam:

- Arma 2 (app 33910)
- Arma 2: Operation Arrowhead (app 33930)
- Arma 2: DayZ Mod (app 224580, free)

Then run `DayZModClassicPatcher.exe` and press **Patch**. Press **Play** when the checklist is clear. The first time, Play opens Arma 2 so it can create your profile. Reach the main menu, close it, and press Play again.

## What Patch does

- Links Steam's `Arma 2 Operation Arrowhead 224580` folder to the real Operation Arrowhead install, so Steam can find `ArmA2OA_BE.exe`. If the DayZ folder already has its own copy of the game, that copy is left alone. If linking is not possible, the game files are copied.
- Writes `steam_appid.txt` as `224580` so the client joins DayZ servers instead of dropping with Session lost. A previous file is saved as `steam_appid.txt.bak`.
- Points the Arma 2 and Operation Arrowhead registry entries at the local folders, and launches with Arma 2 on the mod line, so Chernarus loads.
- Moves the old corepatch files Bohemia names for the "You were kicked off the game" error into `dayzmod-patcher-backup`.
- Installs Visual C++ 2010 x86 and Visual C++ 2015-2022 x86 when they are missing.
- On Windows 11 24H2, applies Bohemia's BattlEye fix when the archive is next to the program or in Downloads. The file is named `BE_A2OA_v164_2024_Windows11_fix_v2.7z`. Download it from the [Bohemia Windows 10/11 guide](https://community.bistudio.com/wiki/Arma_2:_Operation_Arrowhead:_Windows_10/11_Installation). The previous BattlEye executable is saved beside the new one.
- Adds a **DayZ Mod** shortcut on the desktop. On a PC with at least 4 GB of memory, Play and that shortcut pass `-maxMem=2047`. That is the highest value this 32-bit engine accepts. Without it, the game picks somewhere from 512 MB to 1536 MB on its own.

The game executable itself is not modified. Patch does not ask Steam to run as administrator.

The first menu after the BattlEye fix can stay black for a few minutes. Leave that window open.

## Build

.NET Framework 4.7.2. The program asks for administrator rights because the Steam library is often under Program Files and the registry entries require it.

```
msbuild DayZModClassicPatcher.sln /t:Build /p:Configuration=Release
```
