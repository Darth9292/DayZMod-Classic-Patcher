using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DayZModClassicPatcher
{
    internal static class PatchWork
    {
        const string AppId = "224580";
        const string EpochAppId = "33930";
        const string EpochClientUrl = "https://drive.usercontent.google.com/download?id=19iCJevU008g311vsxJNR0PjYmkSv36YK&export=download&confirm=t";
        const string EpochArchivePassword = "123456";
        const long EpochMinimumBytes = 4000000000L;
        const string DgoBase = "https://raw.githubusercontent.com/Darth9292/DayZ-Epoch-DGO-Edition/Release_1.0.7.3/PACKEDMOD/";
        const string Wiki = "https://community.bistudio.com/wiki/Arma_2:_Operation_Arrowhead:_Windows_10/11_Installation";
        const string BattlEyeFixUrl = "https://community.bistudio.com/wikidata/external-data/arma2oa/arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z";
        const string FixedLauncherHash = "f26c8c4823db745df11c41ad6d21807c5262b07c1a05be3d08e3f0798afa38ed";
        const string SevenZipHash = "256feca8e274e5da655e2a284fabafd9f554365eb164862089dacd4e8276d282";
        const string BattlEyeFixHash = "155452ba9b6aac9d355ea18489ea4959e3645bd163d523c0d7553442524e2b8e";
        const string EpochArchiveHash = "9eb090d960db714bc59932d73f1df7c5e331b50ba830e5b84e95887a5c901678";
        const string CodePboHash = "51896a8742efd0a0b5211dff3972af7ccdf333613a53522001370c7a006dec59";
        const string CodeSignHash = "5580de91a7f806c387f20a8f8fc4a2b416ee32a4f14bdb556e3d3d64cd56e53d";
        const string DgoKeyHash = "93c1ebd5b920546e84d4dd18f9c2ed5fa4d133c1f7ec087f0683e99a485bb4d5";
        const string ModCppHash = "d4a664b5bc366f380a96da59334b42af07d82b7224f6b00fefe88c3a2dd4151b";
        static readonly Encoding PlainText = new UTF8Encoding(false);

        static readonly string[] FixNames =
        {
            "BE_A2OA_v164_2024_Windows11_fix_v2.7z",
            "arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z",
            "BE_A2OA_v164_2024_Windows11_fix.7z"
        };

        public static List<string> Check()
        {
            var lines = new List<string>();
            lines.Add("Keep this program. DayZ Classic Patcher " + PatchUpdate.DisplayVersion + " checks for updates when it opens and installs a newer copy by itself.");
            InstallLayout layout = InstallLayout.Find();
            lines.Add(layout.SteamExe == null
                ? "Steam was not found."
                : "Steam: " + layout.SteamExe);
            lines.Add(layout.Arma2 == null
                ? "Arma 2 is not installed. Install app 33910 in Steam, then press Check."
                : "Arma 2: " + layout.Arma2);
            lines.Add(layout.Arrowhead == null
                ? "Operation Arrowhead is not installed. Install app 33930 in Steam, then press Check."
                : "Operation Arrowhead: " + layout.Arrowhead);

            if (layout.Arrowhead != null && !string.IsNullOrEmpty(layout.SteamDayzFolder)
                && !SamePath(layout.Arrowhead, layout.SteamDayzFolder))
            {
                if (!Directory.Exists(layout.SteamDayzFolder))
                    lines.Add("Steam looks for a second folder named Arma 2 Operation Arrowhead 224580. Play DayZ and DGO Epoch link it to the real game.");
                else if (InstallLayout.IsReparsePoint(layout.SteamDayzFolder))
                    lines.Add("Steam's DayZ folder is linked to Operation Arrowhead.");
                else if (InstallLayout.HasFile(layout.SteamDayzFolder, "ArmA2OA_BE.exe") || InstallLayout.HasFile(layout.SteamDayzFolder, "ArmA2OA.exe"))
                    lines.Add("Steam's DayZ folder is a separate copy of the game.");
                else
                    lines.Add("Steam's DayZ folder has no game executable. Play DayZ and DGO Epoch link it to the real game.");
            }

            if (layout.Arrowhead != null)
            {
                string token = InstallLayout.DayzToken(layout.Arrowhead) ?? InstallLayout.DayzToken(layout.SteamDayzFolder);
                lines.Add(token == null
                    ? "The DayZ mod folder is missing. Install the free Arma 2 DayZ Mod (app 224580) in Steam."
                    : "DayZ mod folder " + token + " is present.");
                string epochFolder = layout.LaunchFolder() ?? layout.Arrowhead;
                if (HasEpoch(epochFolder))
                {
                    string missing = MissingEpochAddons(Path.Combine(epochFolder, "@DayZ_Epoch"));
                    lines.Add(missing.Length == 0
                        ? "DayZ Epoch is installed, including the weapons and vehicles those servers require."
                        : "DayZ Epoch is installed, but these addons are missing: " + missing + ".");
                    string epochMod = Path.Combine(epochFolder, "@DayZ_Epoch");
                    LoadPackSums();
                    if (HasDgoClient(epochMod))
                        lines.Add("The DGO Edition 1.0.7.3 pack is installed.");
                    else if (HasOfficialClient(epochMod))
                        lines.Add("The official Epoch pack is installed. Press DGO Epoch to install the DGO pack.");
                    else
                        lines.Add("dayz_code.pbo has no Epoch signature. Press DGO Epoch.");
                }
                else
                {
                    lines.Add("DayZ Epoch 1.0.7.1 is not installed. DGO Epoch downloads the client and adds a DayZ Epoch shortcut.");
                }
                lines.Add("The DayZ Mod shortcut writes steam_appid.txt as 224580 when it starts. The DayZ Epoch shortcut writes 33930.");
                lines.Add(SteamApiStatus(layout));
                if (RootAddons(layout.Arrowhead) != null)
                    lines.Add("Operation Arrowhead has an AddOns folder in the game root. That copy can get you kicked. DGO Epoch moves it aside.");
            }

            lines.Add(SteamClientStatus(layout));
            if (BetaSelected(layout))
                lines.Add("A Steam beta branch is selected for Arma 2, Operation Arrowhead, or DayZ Mod. Set the betas tab to None.");
            lines.Add(HasProfile()
                ? "An Arma 2 profile already exists."
                : "Arma 2 has not been opened yet. Play opens it first so the profile can be created.");
            lines.Add(HasOaProfile()
                ? "Operation Arrowhead has been opened before."
                : "Operation Arrowhead has not been opened yet. Play opens it once so BattlEye can install.");
            lines.Add(RuntimeInstalled(@"SOFTWARE\WOW6432Node\Microsoft\VisualStudio\10.0\VC\VCRedist\x86")
                ? "Visual C++ 2010 x86 is installed."
                : "Visual C++ 2010 x86 is missing. Play DayZ and DGO Epoch install it.");
            lines.Add(RuntimeInstalled(@"SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86")
                ? "Visual C++ 2015-2022 x86 is installed."
                : "Visual C++ 2015-2022 x86 is missing. Play DayZ and DGO Epoch install it.");
            lines.Add(PlentyOfMemory()
                ? "Play asks the game to use 2047 MB, the most this 32-bit engine allows."
                : "This PC has under 4 GB of memory, so the game keeps its automatic memory limit.");

            int build = WindowsBuild();
            if (build >= 26100)
            {
                if (layout.Arrowhead == null)
                    lines.Add("Play DayZ and DGO Epoch install Bohemia's Windows 11 BattlEye launcher after Operation Arrowhead is installed.");
                else if (BattlEyeLauncherInstalled(layout))
                    lines.Add("Bohemia's Windows 11 BattlEye launcher is installed.");
                else
                    lines.Add("Windows cannot open the current BattlEye launcher. Play DayZ and DGO Epoch replace it with Bohemia's Windows 11 fix.");
            }
            else
            {
                lines.Add("This Windows build does not need the 24H2 BattlEye fix.");
            }

            if (HasOaCorepatch(layout))
                lines.Add("CorePatch is in the game. DayZ Epoch loads it. Play DayZ and the DayZ Mod shortcut move it aside so DayZ Mod does not kick you.");
            else if (CorepatchBackupPresent(layout))
                lines.Add("CorePatch is stored in dayzmod-patcher-backup. Play Epoch and the DayZ Epoch shortcut put it back before the game starts.");
            else if (layout.LaunchFolder() != null && HasEpoch(layout.LaunchFolder() ?? layout.Arrowhead))
                lines.Add("CorePatch is missing. DayZ Epoch needs it for the original weapon classes.");
            if (layout.Arrowhead != null && HasEpoch(layout.LaunchFolder() ?? layout.Arrowhead)
                && !File.Exists(Path.Combine(layout.Arrowhead, "Keys", "DayZEpoch1071.bikey")))
                lines.Add("Keys is missing DayZEpoch1071.bikey. DGO Epoch copies that public key.");

            return lines;
        }

        public static void Patch(Action<string> log)
        {
            InstallLayout layout = InstallLayout.Find();
            if (layout.Arrowhead == null)
            {
                log("Install Arma 2: Operation Arrowhead in Steam first.");
                return;
            }

            if (GameRunning())
            {
                log("Close Arma 2 first. CorePatch cannot be moved while the game is open, and a partial move leaves unsigned files in the running client.");
                return;
            }

            LinkSteamFolder(layout, log);
            layout = InstallLayout.Find();
            EnsureSteamApi(layout, log);
            WriteAppId(layout.Arrowhead, log);
            if (!string.IsNullOrEmpty(layout.SteamDayzFolder) && Directory.Exists(layout.SteamDayzFolder))
                WriteAppId(layout.SteamDayzFolder, log);
            WriteRegistry(layout, log);
            MoveCorepatch(layout, log);
            MoveRootAddons(layout, log);
            InstallRuntimes(log);
            ApplyBattlEyeFix(layout, log);
            bool epoch = InstallEpoch(layout, log);
            if (epoch)
                RestoreCorepatch(layout, log);
            try
            {
                WriteLauncher(layout, epoch, log);
            }
            catch (Exception ex)
            {
                log("Could not create the desktop shortcut: " + ex.Message);
            }
            log(epoch
                ? "DGO Epoch finished. DayZ Mod and DayZ Epoch each have a desktop shortcut."
                : "Finished. The DayZ Mod shortcut is on the desktop.");
        }

        public static void PlayDayZ(Action<string> log)
        {
            PlayGame(log, false);
        }

        public static void PlayEpoch(Action<string> log)
        {
            PlayGame(log, true);
        }

        static void PlayGame(Action<string> log, bool epoch)
        {
            InstallLayout layout = InstallLayout.Find();
            if (layout.Arma2 == null || layout.Arrowhead == null)
            {
                log("Install Arma 2 and Operation Arrowhead in Steam first.");
                return;
            }

            if (!HasProfile())
            {
                string arma2 = InstallLayout.FindFile(layout.Arma2, "arma2.exe");
                log("Opening Arma 2 so it can create your profile. Reach the main menu, close the game, then press the same button again.");
                Process.Start(new ProcessStartInfo
                {
                    FileName = arma2,
                    WorkingDirectory = layout.Arma2,
                    Arguments = "-nosplash -skipIntro",
                    UseShellExecute = true
                });
                return;
            }

            if (!HasOaProfile())
            {
                EnsureSteam(layout, log);
                string oa = InstallLayout.FindFile(layout.Arrowhead, "ArmA2OA_BE.exe")
                    ?? InstallLayout.FindFile(layout.Arrowhead, "ArmA2OA.exe");
                log("Opening Operation Arrowhead so BattlEye can install. Reach the main menu, close the game, then press the same button again.");
                Process.Start(new ProcessStartInfo
                {
                    FileName = oa,
                    WorkingDirectory = layout.Arrowhead,
                    Arguments = "-nosplash -skipIntro",
                    UseShellExecute = true
                });
                return;
            }

            if (GameRunning())
            {
                log("Close Arma 2 first. CorePatch cannot be moved while the game is open, and a partial move leaves unsigned files in the running client.");
                return;
            }

            if (!epoch)
            {
                PrepareDayZClient(layout, log);
                layout = InstallLayout.Find();
            }

            EnsureSteam(layout, log);
            string folder = layout.LaunchFolder();
            string exe = InstallLayout.FindFile(folder, "ArmA2OA_BE.exe") ?? InstallLayout.FindFile(folder, "ArmA2OA.exe");
            if (exe == null)
            {
                log(epoch
                    ? "The game executable is still missing. Press DGO Epoch."
                    : "The game executable is still missing. Verify Operation Arrowhead in Steam.");
                return;
            }

            string name = epoch ? "DayZ Epoch" : "DayZ Mod";
            if (!epoch)
            {
                string token = InstallLayout.DayzToken(folder) ?? InstallLayout.DayzToken(layout.Arrowhead);
                if (token == null)
                {
                    log("The DayZ mod folder is missing. Install the free Arma 2 DayZ Mod (app 224580) in Steam.");
                    return;
                }

                MoveCorepatch(layout, log);
                if (CorepatchFiles(layout).Count > 0)
                {
                    log("CorePatch is still in the game. DayZ Mod kicks that client. Close anything using those files, then press Play DayZ again.");
                    return;
                }

                log("CorePatch is out of the game. DayZ Mod does not load it.");
            }

            if (epoch && !HasEpoch(folder))
            {
                log("DayZ Epoch is not installed yet. Press DGO Epoch and leave it until the client download finishes.");
                return;
            }

            if (epoch)
            {
                string epochMod = Path.Combine(folder, "@DayZ_Epoch");
                LoadPackSums();
                if (HasDgoClient(epochMod))
                    log("This launch uses the DGO Edition pack.");
                else if (HasOfficialClient(epochMod))
                {
                    log("The official Epoch pack is installed. Press DGO Epoch before joining.");
                    return;
                }
                else
                {
                    log("dayz_code.pbo has no Epoch signature. Press DGO Epoch before joining.");
                    return;
                }

                RestoreCorepatch(layout, log);
                if (!HasOaCorepatch(layout))
                {
                    log("DayZ Epoch needs CorePatch in Expansion\\Addons. Install CorePatch, then press Play Epoch again.");
                    return;
                }

                if (!CorepatchSigned(layout))
                {
                    log("CorePatch is in the game, but its signature files are missing. Press Play Epoch again after the signatures are back.");
                    return;
                }

                log("CorePatch is in the game. DayZ Epoch loads the original weapon parents from it.");
            }

            string appId = epoch ? EpochAppId : AppId;
            string mod = epoch ? EpochModArgument(layout) : ModArgument(layout);
            UseLauncherMod(layout, epoch, log);
            WriteGameShortcut(folder, name, mod, appId, log);
            string command = Path.Combine(folder, name + ".cmd");
            log(PlentyOfMemory()
                ? "Starting " + name + " with a 2047 MB memory limit. The first menu can stay black for a few minutes. Leave the window open."
                : "Starting " + name + ". The first menu can stay black for a few minutes. Leave the window open.");
            if (epoch)
                log("This launch lists Epoch servers. Mods: " + mod + ".");
            else
                log("This launch lists DayZ Mod servers. Mods: " + mod + ".");
            // The desktop shortcut runs this same command file. Starting the exe through the shell drops the mod line.
            Process.Start(new ProcessStartInfo
            {
                FileName = command,
                WorkingDirectory = folder,
                UseShellExecute = true
            });
        }

        static void PrepareDayZClient(InstallLayout layout, Action<string> log)
        {
            if (layout == null || layout.Arrowhead == null)
                return;

            LinkSteamFolder(layout, log);
            layout = InstallLayout.Find();
            EnsureSteamApi(layout, log);
            WriteAppId(layout.Arrowhead, log);
            if (!string.IsNullOrEmpty(layout.SteamDayzFolder) && Directory.Exists(layout.SteamDayzFolder))
                WriteAppId(layout.SteamDayzFolder, log);
            WriteRegistry(layout, log);
            MoveRootAddons(layout, log);
            InstallRuntimes(log);
            ApplyBattlEyeFix(layout, log);
            try
            {
                WriteLauncher(layout, HasEpoch(layout.LaunchFolder() ?? layout.Arrowhead), log);
            }
            catch (Exception ex)
            {
                log("Could not create the desktop shortcut: " + ex.Message);
            }
        }

        static void LinkSteamFolder(InstallLayout layout, Action<string> log)
        {
            string steamDayz = layout.SteamDayzFolder;
            if (string.IsNullOrEmpty(steamDayz) || SamePath(steamDayz, layout.Arrowhead))
            {
                log("The game is already in the folder Steam expects.");
                return;
            }

            if (!Directory.Exists(steamDayz))
            {
                CreateJunction(steamDayz, layout.Arrowhead, log);
                return;
            }

            if (InstallLayout.IsReparsePoint(steamDayz))
            {
                log("Steam's DayZ folder is already linked.");
                return;
            }

            if (InstallLayout.HasFile(steamDayz, "ArmA2OA.exe") || InstallLayout.HasFile(steamDayz, "ArmA2OA_BE.exe"))
            {
                log("Steam's DayZ folder already contains the game, so it was left as its own copy.");
                return;
            }

            log("Moving DayZ files into Operation Arrowhead.");
            try
            {
                MergeInto(steamDayz, layout.Arrowhead);
            }
            catch (Exception ex)
            {
                log("Could not move every file: " + ex.Message);
            }

            string leftover = Path.Combine(Path.GetDirectoryName(steamDayz), "Arma 2 Operation Arrowhead 224580 leftover");
            if (Directory.Exists(leftover))
                log("Files that were already in both folders were moved to " + leftover);

            if (Directory.GetFileSystemEntries(steamDayz).Length == 0)
            {
                Directory.Delete(steamDayz);
                CreateJunction(steamDayz, layout.Arrowhead, log);
                return;
            }

            log("Linking was not possible, so the game files are being copied into Steam's DayZ folder. This can take a while.");
            int code = Run("robocopy", "\"" + layout.Arrowhead + "\" \"" + steamDayz + "\" /E /XO /R:1 /W:1 /NFL /NDL /NJH /NJS", null, -1);
            if (code >= 8)
                log("Copying the game finished with robocopy code " + code + ".");
            else
                log("Steam's DayZ folder now contains the game.");
        }

        static void MergeInto(string source, string destination)
        {
            foreach (string entry in Directory.GetFileSystemEntries(source))
            {
                string name = Path.GetFileName(entry);
                string target = Path.Combine(destination, name);
                if (!File.Exists(target) && !Directory.Exists(target))
                {
                    MoveEntry(entry, target);
                    continue;
                }

                bool sourceDir = Directory.Exists(entry) && !InstallLayout.IsReparsePoint(entry);
                bool targetDir = Directory.Exists(target);
                if (sourceDir && targetDir && FileCount(entry) > FileCount(target))
                {
                    string backup = target + ".bak-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                    MoveEntry(target, backup);
                    MoveEntry(entry, target);
                    continue;
                }

                string leftover = Path.Combine(Path.GetDirectoryName(source), "Arma 2 Operation Arrowhead 224580 leftover");
                Directory.CreateDirectory(leftover);
                string parked = Path.Combine(leftover, name);
                if (File.Exists(parked) || Directory.Exists(parked))
                    parked = parked + "-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                MoveEntry(entry, parked);
            }
        }

        static void MoveEntry(string source, string destination)
        {
            if ((File.GetAttributes(source) & FileAttributes.Directory) != 0)
                Directory.Move(source, destination);
            else
                File.Move(source, destination);
        }

        static int FileCount(string folder)
        {
            try
            {
                return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        static void CreateJunction(string link, string target, Action<string> log)
        {
            int code = Run("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"");
            if (code == 0 && InstallLayout.IsReparsePoint(link))
                log("Linked Steam's DayZ folder to Operation Arrowhead.");
            else
                log("Could not link the DayZ folder (mklink code " + code + ").");
        }

        static void WriteAppId(string folder, Action<string> log)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;
            string path = Path.Combine(folder, "steam_appid.txt");
            string current = "";
            if (File.Exists(path))
            {
                try { current = File.ReadAllText(path).Trim(); }
                catch (Exception) { current = ""; }
            }
            if (current == AppId)
                return;
            if (current.Length > 0)
            {
                try { File.Copy(path, path + ".bak", true); }
                catch (Exception) { }
            }
            File.WriteAllText(path, AppId, PlainText);
            log("Wrote steam_appid.txt 224580 in " + folder);
        }

        static string ReadAppId(string folder)
        {
            if (string.IsNullOrEmpty(folder))
                return "";
            string path = Path.Combine(folder, "steam_appid.txt");
            if (!File.Exists(path))
                return "";
            try { return File.ReadAllText(path).Trim(); }
            catch (Exception) { return ""; }
        }

        static void WriteRegistry(InstallLayout layout, Action<string> log)
        {
            try
            {
                if (layout.Arma2 != null)
                    WriteMain("ArmA 2", layout.Arma2);
                WriteMain("ArmA 2 OA", layout.Arrowhead);
                log("Pointed the game's registry entries at the local installs.");
            }
            catch (Exception ex)
            {
                log("Could not write the game registry entries: " + ex.Message);
            }
        }

        static void WriteMain(string name, string path)
        {
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\WOW6432Node\Bohemia Interactive Studio\" + name))
            {
                if (key != null)
                    key.SetValue("MAIN", path);
            }
        }

        static void MoveCorepatch(InstallLayout layout, Action<string> log)
        {
            var moved = new List<string[]>();
            foreach (string file in CorepatchFiles(layout))
            {
                try
                {
                    string root = CorepatchRoot(layout, file);
                    string relative = file.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string backup = Path.Combine(root, "dayzmod-patcher-backup", relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(backup));
                    if (File.Exists(backup))
                        backup = backup + ".bak";
                    File.Move(file, backup);
                    moved.Add(new[] { backup, file, relative });
                    log("Moved " + relative + " out of the game. It is in dayzmod-patcher-backup.");
                }
                catch (Exception ex)
                {
                    log("Could not move " + file + ": " + ex.Message);
                    for (int i = moved.Count - 1; i >= 0; i--)
                    {
                        try
                        {
                            if (File.Exists(moved[i][0]) && !File.Exists(moved[i][1]))
                                File.Move(moved[i][0], moved[i][1]);
                        }
                        catch (Exception restoreEx)
                        {
                            log("Could not put " + moved[i][2] + " back: " + restoreEx.Message);
                        }
                    }

                    return;
                }
            }
        }

        static List<string> CorepatchFiles(InstallLayout layout)
        {
            var files = new List<string>();
            AddIfExists(files, layout.Arma2, Path.Combine("Addons", "corepatch_a2.pbo"));
            AddIfExists(files, layout.Arma2, Path.Combine("Addons", "corepatch_a2.pbo.bi.bisign"));
            AddIfExists(files, layout.Arma2, Path.Combine("Addons", "corepatch_a2.pbo.bi2.bisign"));
            AddIfExists(files, layout.Arma2, "corepatch_a2.pbo");
            AddIfExists(files, layout.Arma2, "corepatch_a2.pbo.bi.bisign");
            AddIfExists(files, layout.Arma2, "corepatch_a2.pbo.bi2.bisign");
            foreach (string root in OaRoots(layout))
            {
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch.pbo"));
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch.pbo.bi.bisign"));
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch.pbo.bi2.bisign"));
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch2.pbo"));
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch2.pbo.bi.bisign"));
                AddIfExists(files, root, Path.Combine("Expansion", "Addons", "corepatch2.pbo.bi2.bisign"));
            }
            return files;
        }

        static List<string> OaRoots(InstallLayout layout)
        {
            var roots = new List<string>();
            if (layout == null)
                return roots;
            AddOaRoot(roots, layout.LaunchFolder());
            AddOaRoot(roots, layout.Arrowhead);
            if (!string.IsNullOrEmpty(layout.SteamDayzFolder) && Directory.Exists(layout.SteamDayzFolder) && !InstallLayout.IsReparsePoint(layout.SteamDayzFolder))
                AddOaRoot(roots, layout.SteamDayzFolder);
            return roots;
        }

        static void AddOaRoot(List<string> roots, string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;
            foreach (string existing in roots)
            {
                if (SamePath(existing, folder))
                    return;
            }
            roots.Add(folder);
        }

        static string CorepatchRoot(InstallLayout layout, string file)
        {
            if (IsUnder(file, layout.Arma2))
                return layout.Arma2;
            foreach (string root in OaRoots(layout))
            {
                if (IsUnder(file, root))
                    return root;
            }
            return layout.Arrowhead;
        }

        static void AddIfExists(List<string> files, string root, string relative)
        {
            if (string.IsNullOrEmpty(root))
                return;
            string path = Path.Combine(root, relative);
            if (File.Exists(path))
                files.Add(path);
        }

        static bool HasOaCorepatch(InstallLayout layout)
        {
            if (layout == null)
                return false;
            string folder = layout.LaunchFolder() ?? layout.Arrowhead;
            if (string.IsNullOrEmpty(folder))
                return false;
            string path = Path.Combine(folder, "Expansion", "Addons", "corepatch.pbo");
            return File.Exists(path) && new FileInfo(path).Length > 1000000L;
        }

        static bool CorepatchSigned(InstallLayout layout)
        {
            if (!HasOaCorepatch(layout))
                return false;
            string oaRoot = layout.LaunchFolder() ?? layout.Arrowhead;
            string oa = Path.Combine(oaRoot, "Expansion", "Addons");
            if (!File.Exists(Path.Combine(oa, "corepatch.pbo.bi.bisign")) && !File.Exists(Path.Combine(oa, "corepatch.pbo.bi2.bisign")))
                return false;
            if (layout.Arma2 == null)
                return true;
            string a2 = Path.Combine(layout.Arma2, "Addons", "corepatch_a2.pbo");
            if (!File.Exists(a2))
                a2 = Path.Combine(layout.Arma2, "corepatch_a2.pbo");
            if (!File.Exists(a2))
                return true;
            string bisign = a2 + ".bi.bisign";
            string bisign2 = a2 + ".bi2.bisign";
            return File.Exists(bisign) || File.Exists(bisign2);
        }

        static bool GameRunning()
        {
            return Process.GetProcessesByName("ArmA2OA").Length > 0
                || Process.GetProcessesByName("ArmA2OA_BE").Length > 0
                || Process.GetProcessesByName("arma2").Length > 0;
        }

        static bool CorepatchBackupPresent(InstallLayout layout)
        {
            foreach (string root in OaRoots(layout))
            {
                if (File.Exists(Path.Combine(root, "dayzmod-patcher-backup", "Expansion", "Addons", "corepatch.pbo")))
                    return true;
            }
            if (layout.Arma2 != null
                && File.Exists(Path.Combine(layout.Arma2, "dayzmod-patcher-backup", "Addons", "corepatch_a2.pbo")))
                return true;
            return false;
        }

        static void RestoreCorepatch(InstallLayout layout, Action<string> log)
        {
            if (layout == null)
                return;
            foreach (string root in OaRoots(layout))
            {
                RestoreCorepatchFolder(
                    root,
                    Path.Combine("Expansion", "Addons"),
                    new[] { "corepatch.pbo", "corepatch.pbo.bi.bisign", "corepatch.pbo.bi2.bisign", "corepatch2.pbo", "corepatch2.pbo.bi.bisign", "corepatch2.pbo.bi2.bisign" },
                    log);
            }
            RestoreCorepatchFolder(
                layout.Arma2,
                "AddOns",
                new[] { "corepatch_a2.pbo", "corepatch_a2.pbo.bi.bisign", "corepatch_a2.pbo.bi2.bisign" },
                log);
            RestoreCorepatchFile(layout.Arma2, "corepatch_a2.pbo", Path.Combine("AddOns", "corepatch_a2.pbo"), log);
            RestoreCorepatchFile(layout.Arma2, "corepatch_a2.pbo.bi.bisign", Path.Combine("AddOns", "corepatch_a2.pbo.bi.bisign"), log);
            RestoreCorepatchFile(layout.Arma2, "corepatch_a2.pbo.bi2.bisign", Path.Combine("AddOns", "corepatch_a2.pbo.bi2.bisign"), log);
        }

        static void RestoreCorepatchFolder(string root, string relativeFolder, string[] names, Action<string> log)
        {
            if (string.IsNullOrEmpty(root))
                return;
            foreach (string name in names)
            {
                RestoreCorepatchFile(root, Path.Combine("dayzmod-patcher-backup", relativeFolder, name), Path.Combine(relativeFolder, name), log);
                RestoreCorepatchFile(root, Path.Combine("dayzmod-patcher-backup", relativeFolder, name + ".bak"), Path.Combine(relativeFolder, name), log);
            }
        }

        static void RestoreCorepatchFile(string root, string sourceRelative, string destRelative, Action<string> log)
        {
            if (string.IsNullOrEmpty(root))
                return;
            string source = Path.Combine(root, sourceRelative);
            string dest = Path.Combine(root, destRelative);
            if (!File.Exists(source))
                return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if (File.Exists(dest))
                {
                    if (string.Equals(Sha256File(dest), Sha256File(source), StringComparison.OrdinalIgnoreCase))
                        return;
                    File.Copy(source, dest, true);
                }
                else
                {
                    File.Move(source, dest);
                }
                log("Put " + destRelative + " back so DayZ Epoch can load CorePatch.");
            }
            catch (Exception ex)
            {
                log("Could not restore " + destRelative + ": " + ex.Message);
            }
        }

        static void InstallRuntimes(Action<string> log)
        {
            InstallRuntime(
                log,
                "Visual C++ 2010 x86",
                @"SOFTWARE\WOW6432Node\Microsoft\VisualStudio\10.0\VC\VCRedist\x86",
                "https://download.microsoft.com/download/C/6/D/C6D0FD4E-9E53-4897-9B91-836EBA2AACD3/vcredist_x86.exe",
                "vcredist_2010_x86.exe",
                "/q /norestart");
            InstallRuntime(
                log,
                "Visual C++ 2015-2022 x86",
                @"SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86",
                "https://aka.ms/vs/17/release/vc_redist.x86.exe",
                "vc_redist.x86.exe",
                "/install /quiet /norestart");
        }

        static void InstallRuntime(Action<string> log, string name, string registry, string url, string fileName, string arguments)
        {
            if (RuntimeInstalled(registry))
            {
                log(name + " is already installed.");
                return;
            }
            string folder = CacheFolder();
            string file = Path.Combine(folder, fileName);
            try
            {
                if (!File.Exists(file))
                {
                    log("Downloading " + name + ".");
                    Download(url, file);
                }
                log("Installing " + name + ".");
                int code = Run(file, arguments, null, 300000);
                if (code == 0 || code == 1638 || code == 3010 || code == 5100)
                    log(name + " is installed.");
                else
                    log(name + " installer returned code " + code + ".");
            }
            catch (Exception ex)
            {
                log("Could not install " + name + ": " + ex.Message);
            }
        }

        static bool RuntimeInstalled(string subkey)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(subkey))
                {
                    if (key == null)
                        return false;
                    object value = key.GetValue("Installed");
                    return value is int && (int)value == 1;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        static void ApplyBattlEyeFix(InstallLayout layout, Action<string> log)
        {
            if (WindowsBuild() < 26100)
            {
                log("This Windows build does not need the 24H2 BattlEye fix.");
                return;
            }

            if (Process.GetProcessesByName("ArmA2OA").Length > 0 || Process.GetProcessesByName("ArmA2OA_BE").Length > 0)
            {
                log("Close Arma 2, then press DGO Epoch again so the BattlEye launcher can be replaced.");
                return;
            }

            List<string> targets = BattlEyeTargets(layout);
            if (targets.Count == 0)
            {
                log("Install Operation Arrowhead before the BattlEye launcher can be replaced.");
                return;
            }
            if (BattlEyeLauncherInstalled(layout))
            {
                log("Bohemia's Windows 11 BattlEye launcher is already installed.");
                return;
            }

            string archive = ResolveFixArchive(log);
            if (archive == null || !string.Equals(Sha256File(archive), BattlEyeFixHash, StringComparison.OrdinalIgnoreCase))
            {
                log("Bohemia's Windows 11 BattlEye fix is not available.");
                log("The page is " + Wiki);
                return;
            }

            Unblock(archive);
            string extract = Path.Combine(CacheFolder(), "battleye-fix");
            if (Directory.Exists(extract))
                Directory.Delete(extract, true);
            Directory.CreateDirectory(extract);
            string seven = EnsureSevenZip(log);
            log("Extracting the BattlEye fix.");
            int code = Run(seven, "x -y -o\"" + extract + "\" \"" + archive + "\"");
            if (code != 0)
            {
                log("7-Zip could not open the BattlEye archive (code " + code + ").");
                return;
            }

            string battlEye = FindNamedDirectory(extract, "BattlEye");
            if (battlEye == null)
            {
                log("The archive does not contain a BattlEye folder.");
                return;
            }

            string sourceGame = Path.GetDirectoryName(battlEye);
            string extractedLauncher = InstallLayout.FindFile(sourceGame, "ArmA2OA_BE.exe");
            if (extractedLauncher == null || !string.Equals(Sha256File(extractedLauncher), FixedLauncherHash, StringComparison.OrdinalIgnoreCase))
            {
                log("The BattlEye archive did not contain Bohemia's Windows 11 launcher.");
                return;
            }
            foreach (string game in targets)
                InstallBattlEyeFiles(sourceGame, battlEye, game, log);

            string install = Path.Combine(targets[0], "BattlEye", "Install_BattlEye.bat");
            if (File.Exists(install))
            {
                log("Installing BattlEye.");
                Unblock(install);
                Run(install, "", Path.GetDirectoryName(install), 120000, true);
            }
            log("Windows 11 BattlEye fix applied.");
        }

        static void InstallBattlEyeFiles(string sourceGame, string battlEye, string game, Action<string> log)
        {
            CopyBattlEye(battlEye, Path.Combine(game, "BattlEye"), log);
            foreach (string exe in Directory.GetFiles(sourceGame, "*.exe"))
            {
                if (Path.GetFileName(exe).IndexOf("BE", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                string dest = Path.Combine(game, Path.GetFileName(exe));
                if (File.Exists(dest) && !string.Equals(Sha256File(dest), Sha256File(exe), StringComparison.OrdinalIgnoreCase))
                {
                    string backup = dest + ".before-win11-fix";
                    if (!File.Exists(backup))
                        File.Copy(dest, backup);
                }
                File.Copy(exe, dest, true);
                Unblock(dest);
                log("Replaced " + Path.GetFileName(exe) + " in " + game + ".");
            }
        }

        static void CopyBattlEye(string source, string destination, Action<string> log)
        {
            Directory.CreateDirectory(destination);
            foreach (string dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                string relative = dir.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar);
                Directory.CreateDirectory(Path.Combine(destination, relative));
            }
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar);
                string dest = Path.Combine(destination, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(file, dest, true);
                Unblock(dest);
            }
            log("Updated the BattlEye folder.");
        }

        static string FindNamedDirectory(string root, string name)
        {
            foreach (string dir in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFileName(dir), name, StringComparison.OrdinalIgnoreCase))
                    return dir;
            }
            return null;
        }

        static List<string> BattlEyeTargets(InstallLayout layout)
        {
            var targets = new List<string>();
            AddBattlEyeTarget(targets, layout.Arrowhead);
            if (!string.IsNullOrEmpty(layout.SteamDayzFolder)
                && Directory.Exists(layout.SteamDayzFolder)
                && !InstallLayout.IsReparsePoint(layout.SteamDayzFolder))
                AddBattlEyeTarget(targets, layout.SteamDayzFolder);
            return targets;
        }

        static void AddBattlEyeTarget(List<string> targets, string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;
            foreach (string existing in targets)
            {
                if (SamePath(existing, folder))
                    return;
            }
            targets.Add(folder);
        }

        static bool BattlEyeLauncherInstalled(InstallLayout layout)
        {
            List<string> targets = BattlEyeTargets(layout);
            if (targets.Count == 0)
                return false;
            foreach (string folder in targets)
            {
                string exe = InstallLayout.FindFile(folder, "ArmA2OA_BE.exe");
                if (exe == null || !string.Equals(Sha256File(exe), FixedLauncherHash, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        static string ResolveFixArchive(Action<string> log)
        {
            string local = FindFixArchive();
            if (IsBattlEyeFix(local))
                return local;
            string bundled = ExtractBundledFix(log);
            if (IsBattlEyeFix(bundled))
                return bundled;
            string downloaded = DownloadBattlEyeFix(log);
            if (IsBattlEyeFix(downloaded))
                return downloaded;
            return null;
        }

        static bool IsBattlEyeFix(string path)
        {
            return Is7z(path) && string.Equals(Sha256File(path), BattlEyeFixHash, StringComparison.OrdinalIgnoreCase);
        }

        static string ExtractBundledFix(Action<string> log)
        {
            string dest = Path.Combine(CacheFolder(), "arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z");
            if (IsBattlEyeFix(dest))
                return dest;
            Assembly assembly = Assembly.GetExecutingAssembly();
            string resourceName = null;
            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (name.EndsWith("arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z", StringComparison.OrdinalIgnoreCase))
                {
                    resourceName = name;
                    break;
                }
            }
            if (resourceName == null)
                return null;
            log("Using the BattlEye fix included with this patcher.");
            using (Stream input = assembly.GetManifestResourceStream(resourceName))
            using (FileStream output = File.Create(dest))
            {
                input.CopyTo(output);
            }
            Unblock(dest);
            return Is7z(dest) ? dest : null;
        }

        static bool Is7z(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;
            try
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    if (stream.Length < 6)
                        return false;
                    byte[] magic = new byte[6];
                    if (stream.Read(magic, 0, 6) != 6)
                        return false;
                    return magic[0] == 0x37 && magic[1] == 0x7A && magic[2] == 0xBC
                        && magic[3] == 0xAF && magic[4] == 0x27 && magic[5] == 0x1C;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        static void Unblock(string path)
        {
            try
            {
                File.Delete(path + ":Zone.Identifier");
            }
            catch (Exception)
            {
            }
        }

        static string Sha256File(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(stream);
                var text = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                    text.Append(value.ToString("x2"));
                return text.ToString();
            }
        }

        static Dictionary<string, string> PackSums;

        static void LoadPackSums()
        {
            PackSums = null;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var request = (HttpWebRequest)WebRequest.Create(DgoBase + "SHA256SUMS");
                request.UserAgent = "DayZModClassicPatcher";
                request.Timeout = 30000;
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    PackSums = ParsePackSums(reader.ReadToEnd());
                }
            }
            catch (Exception)
            {
                PackSums = null;
            }
        }

        static Dictionary<string, string> ParsePackSums(string text)
        {
            var sums = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text))
                return sums;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    continue;
                int split = line.IndexOf(' ');
                if (split <= 0)
                    continue;
                string hash = line.Substring(0, split).Trim();
                string name = line.Substring(split).Trim().TrimStart('*').Replace('\\', '/');
                if (hash.Length == 64 && name.Length > 0)
                    sums[name] = hash;
            }
            return sums;
        }

        static string ExpectedPackHash(string name, string fallback)
        {
            string hash;
            if (PackSums != null && PackSums.TryGetValue(name, out hash) && !string.IsNullOrEmpty(hash)
                && !string.Equals(hash, fallback, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(name + " on GitHub does not match the pack hash built into this patcher.");
            return fallback;
        }

        static void RequirePackHash(string path, string expected, string label)
        {
            if (string.IsNullOrEmpty(expected) || !string.Equals(Sha256File(path), expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(label + " did not match the published pack hash.");
        }

        static string DownloadBattlEyeFix(Action<string> log)
        {
            string dest = Path.Combine(CacheFolder(), "arma2oa-BE_A2OA_v164_2024_Windows11_fix_v2.7z");
            try
            {
                if (!File.Exists(dest) || new FileInfo(dest).Length < 1000000)
                {
                    log("Downloading Bohemia's Windows 11 BattlEye fix.");
                    Download(BattlEyeFixUrl, dest, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36");
                }
                if (IsBattlEyeFix(dest))
                    return dest;
                try { if (File.Exists(dest)) File.Delete(dest); }
                catch (Exception) { }
            }
            catch (Exception ex)
            {
                log("Could not download the BattlEye fix: " + ex.Message);
                try { if (File.Exists(dest)) File.Delete(dest); }
                catch (Exception) { }
            }
            return null;
        }

        static string FindFixArchive()
        {
            var places = new List<string>();
            places.Add(AppDomain.CurrentDomain.BaseDirectory);
            places.Add(CacheFolder());
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            places.Add(downloads);
            foreach (string place in places)
            {
                foreach (string name in FixNames)
                {
                    string path = Path.Combine(place, name);
                    if (File.Exists(path))
                        return path;
                }
            }
            return null;
        }

        static string EnsureSevenZip(Action<string> log)
        {
            string file = Path.Combine(CacheFolder(), "7zr.exe");
            if (File.Exists(file) && string.Equals(Sha256File(file), SevenZipHash, StringComparison.OrdinalIgnoreCase))
                return file;
            log("Downloading 7-Zip.");
            Download("https://www.7-zip.org/a/7zr.exe", file);
            if (!File.Exists(file) || !string.Equals(Sha256File(file), SevenZipHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The 7-Zip download did not match the expected file.");
            return file;
        }

        static bool InstallEpoch(InstallLayout layout, Action<string> log)
        {
            string folder = layout.LaunchFolder() ?? layout.Arrowhead;
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return false;
            if (HasEpoch(folder))
            {
                CopyEpochKey(Path.Combine(folder, "@DayZ_Epoch"), folder, log);
                return FinishEpochPack(folder, log);
            }

            string root = Path.GetPathRoot(folder);
            DriveInfo drive = new DriveInfo(root);
            if (drive.AvailableFreeSpace < 5000000000L)
            {
                log("DayZ Epoch needs about 5 GB free on " + root + ".");
                return false;
            }

            string archive = EnsureEpochArchive(log);
            if (archive == null)
                return false;

            string seven = EnsureSevenZip(log);
            string unpack = Path.Combine(folder, "dayzmod-patcher-epoch-unpack");
            log("Unpacking the DayZ Epoch client.");
            if (!ExtractEpoch(seven, archive, unpack))
            {
                log("7-Zip could not unpack the Epoch client.");
                return false;
            }

            string source = ModRoot(FindNamed(unpack, "dayz_code.pbo"));
            if (source == null || !HasPbo(source, "dayz_epoch.pbo"))
            {
                log("The Epoch client archive did not contain dayz_epoch.pbo.");
                return false;
            }

            string destination = Path.Combine(folder, "@DayZ_Epoch");
            try
            {
                if (Directory.Exists(destination))
                    Directory.Delete(destination, true);
                Directory.Move(source, destination);
            }
            catch (Exception ex)
            {
                log("Could not put @DayZ_Epoch in the game folder. " + ex.Message);
                return false;
            }

            try
            {
                if (Directory.Exists(unpack))
                    Directory.Delete(unpack, true);
            }
            catch (Exception)
            {
            }

            CopyEpochKey(destination, folder, log);
            if (!FinishEpochPack(folder, log))
                return false;
            string missing = MissingEpochAddons(destination);
            if (missing.Length > 0)
                log("The Epoch client is missing " + missing + ".");
            log("Installed DayZ Epoch 1.0.7.1.");
            return HasEpoch(folder);
        }

        static bool HasEpoch(string folder)
        {
            return HasPbo(Path.Combine(folder ?? "", "@DayZ_Epoch"), "dayz_code.pbo")
                && HasPbo(Path.Combine(folder ?? "", "@DayZ_Epoch"), "dayz_epoch.pbo");
        }

        static bool HasPbo(string modFolder, string name)
        {
            if (string.IsNullOrEmpty(modFolder))
                return false;
            return File.Exists(Path.Combine(modFolder, "addons", name))
                || File.Exists(Path.Combine(modFolder, "Addons", name));
        }

        static bool HasDgoClient(string modFolder)
        {
            if (!HasPbo(modFolder, "dayz_code.pbo") || !HasPbo(modFolder, "dayz_code.pbo.DayZEpochDGO.bisign"))
                return false;
            string pbo = FindNamed(modFolder, "dayz_code.pbo");
            string sign = FindNamed(modFolder, "dayz_code.pbo.DayZEpochDGO.bisign");
            string mod = Path.Combine(modFolder, "mod.cpp");
            return pbo != null && sign != null && File.Exists(mod)
                && string.Equals(Sha256File(pbo), ExpectedPackHash("@DayZ_Epoch/addons/dayz_code.pbo", CodePboHash), StringComparison.OrdinalIgnoreCase)
                && string.Equals(Sha256File(sign), ExpectedPackHash("@DayZ_Epoch/addons/dayz_code.pbo.DayZEpochDGO.bisign", CodeSignHash), StringComparison.OrdinalIgnoreCase)
                && string.Equals(Sha256File(mod), ExpectedPackHash("@DayZ_Epoch/mod.cpp", ModCppHash), StringComparison.OrdinalIgnoreCase);
        }

        static bool HasOfficialClient(string modFolder)
        {
            return HasPbo(modFolder, "dayz_code.pbo.DayZEpoch1071.bisign");
        }

        static bool FinishEpochPack(string folder, Action<string> log)
        {
            if (!ApplyDgoClient(folder, log))
                return false;
            log("DayZ Epoch is using the DGO Edition 1.0.7.3 pack.");
            return true;
        }

        static bool ApplyDgoClient(string gameFolder, Action<string> log)
        {
            try
            {
                string folder = Path.Combine(CacheFolder(), "dgo-epoch");
                Directory.CreateDirectory(folder);
                LoadPackSums();
                string code = DownloadChanged(DgoBase + "%40DayZ_Epoch/addons/dayz_code.pbo", Path.Combine(folder, "dayz_code.pbo"), 30000000L, "dayz_code.pbo", log);
                RequirePackHash(code, ExpectedPackHash("@DayZ_Epoch/addons/dayz_code.pbo", CodePboHash), "dayz_code.pbo");
                string codeSign = DownloadChanged(DgoBase + "%40DayZ_Epoch/addons/dayz_code.pbo.DayZEpochDGO.bisign", Path.Combine(folder, "dayz_code.pbo.DayZEpochDGO.bisign"), 400L, "dayz_code.pbo.DayZEpochDGO.bisign", log);
                RequirePackHash(codeSign, ExpectedPackHash("@DayZ_Epoch/addons/dayz_code.pbo.DayZEpochDGO.bisign", CodeSignHash), "dayz_code.pbo.DayZEpochDGO.bisign");
                string key = DownloadChanged(DgoBase + "Keys/DayZEpochDGO.bikey", Path.Combine(folder, "DayZEpochDGO.bikey"), 100L, "DayZEpochDGO.bikey", log);
                RequirePackHash(key, ExpectedPackHash("Keys/DayZEpochDGO.bikey", DgoKeyHash), "DayZEpochDGO.bikey");
                string mod = DownloadChanged(DgoBase + "%40DayZ_Epoch/mod.cpp", Path.Combine(folder, "mod.cpp"), 40L, "mod.cpp", log);
                RequirePackHash(mod, ExpectedPackHash("@DayZ_Epoch/mod.cpp", ModCppHash), "mod.cpp");
                PlacePbo(Path.Combine(gameFolder, "@DayZ_Epoch"), "dayz_code.pbo", code, codeSign);
                File.Copy(mod, Path.Combine(gameFolder, "@DayZ_Epoch", "mod.cpp"), true);
                string keys = Path.Combine(gameFolder, "Keys");
                Directory.CreateDirectory(keys);
                File.Copy(key, Path.Combine(keys, "DayZEpochDGO.bikey"), true);
                log("Installed the DGO Edition 1.0.7.3 dayz_code.pbo and mod.cpp from DayZ-Epoch-DGO-Edition.");
                return true;
            }
            catch (Exception ex)
            {
                log("The DGO Epoch pack could not be downloaded. " + ex.Message);
                return false;
            }
        }

        static string DownloadChanged(string url, string destination, long minimum, string label, Action<string> log)
        {
            string etagPath = destination + ".etag";
            string current = null;
            if (File.Exists(destination) && File.Exists(etagPath) && new FileInfo(destination).Length >= minimum)
                current = File.ReadAllText(etagPath).Trim();
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "DayZModClassicPatcher";
            request.Timeout = 120000;
            request.ReadWriteTimeout = 300000;
            if (!string.IsNullOrEmpty(current))
                request.Headers[HttpRequestHeader.IfNoneMatch] = current;
            HttpWebResponse response;
            try
            {
                response = (HttpWebResponse)request.GetResponse();
            }
            catch (WebException ex)
            {
                var failed = ex.Response as HttpWebResponse;
                if (failed != null && failed.StatusCode == HttpStatusCode.NotModified)
                {
                    failed.Close();
                    return destination;
                }
                if (failed != null)
                    failed.Close();
                throw;
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.NotModified)
                    return destination;
                Stream input = response.GetResponseStream();
                if (response.StatusCode != HttpStatusCode.OK || input == null)
                    throw new InvalidOperationException("Download returned " + ((int)response.StatusCode).ToString());
                log("Downloading DGO Epoch " + label + ".");
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                string temp = destination + ".part";
                TryDelete(temp);
                try
                {
                    using (input)
                    using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buffer = new byte[262144];
                        int read;
                        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                            output.Write(buffer, 0, read);
                    }
                }
                catch
                {
                    TryDelete(temp);
                    throw;
                }

                long length = new FileInfo(temp).Length;
                if (length < minimum || (response.ContentLength > 0 && length != response.ContentLength))
                {
                    TryDelete(temp);
                    throw new InvalidOperationException("The DGO Epoch download for " + label + " was incomplete.");
                }

                TryDelete(destination);
                File.Move(temp, destination);
                string etag = response.Headers[HttpResponseHeader.ETag];
                if (string.IsNullOrEmpty(etag))
                    TryDelete(etagPath);
                else
                    File.WriteAllText(etagPath, etag, PlainText);
            }

            return destination;
        }

        static void PlacePbo(string modFolder, string pboName, string sourcePbo, string sourceSign)
        {
            if (string.IsNullOrEmpty(modFolder) || !Directory.Exists(modFolder))
                throw new InvalidOperationException("The Epoch mod folder is missing.");
            string addons = Path.Combine(modFolder, "addons");
            if (!Directory.Exists(addons))
            {
                string upper = Path.Combine(modFolder, "Addons");
                addons = Directory.Exists(upper) ? upper : addons;
                Directory.CreateDirectory(addons);
            }

            string signature = Path.Combine(addons, Path.GetFileName(sourceSign));
            File.Copy(sourcePbo, Path.Combine(addons, pboName), true);
            File.Copy(sourceSign, signature, true);
            foreach (string old in Directory.GetFiles(addons, pboName + ".*.bisign"))
            {
                if (!string.Equals(Path.GetFileName(old), Path.GetFileName(signature), StringComparison.OrdinalIgnoreCase))
                    File.Delete(old);
            }
        }

        static string MissingEpochAddons(string modFolder)
        {
            string[] names =
            {
                "dayz_code.pbo",
                "dayz_epoch.pbo",
                "dayz_communityweapons.pbo",
                "glt_bh_wreck.pbo",
                "glt_m300t.pbo",
                "pook_h13.pbo",
                "csj_gyroac.pbo",
                "redryder.pbo",
                "anzio.pbo"
            };
            var missing = new List<string>();
            foreach (string name in names)
            {
                if (!HasPbo(modFolder, name))
                    missing.Add(name);
            }
            if (!HasPbo(modFolder, "jetskiyanahui.pbo") && !HasPbo(modFolder, "jetskiyanahuiaddon.pbo"))
                missing.Add("jetskiyanahui.pbo");
            return string.Join(", ", missing.ToArray());
        }

        static bool EpochArchiveReady(string path)
        {
            if (!File.Exists(path))
                return false;
            try
            {
                var info = new FileInfo(path);
                if (info.Length < EpochMinimumBytes)
                    return false;
                using (FileStream stream = File.OpenRead(path))
                {
                    byte[] magic = new byte[6];
                    if (stream.Read(magic, 0, 6) != 6)
                        return false;
                    if (magic[0] != 0x37 || magic[1] != 0x7A || magic[2] != 0xBC
                        || magic[3] != 0xAF || magic[4] != 0x27 || magic[5] != 0x1C)
                        return false;
                }
                return string.Equals(Sha256File(path), EpochArchiveHash, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        static string EnsureEpochArchive(Action<string> log)
        {
            string archive = Path.Combine(CacheFolder(), "DayZ_Epoch_Client_1.0.7.1.7z");
            if (EpochArchiveReady(archive))
                return archive;
            log("Downloading the DayZ Epoch 1.0.7.1 client, about 4.3 GB.");
            try
            {
                DownloadEpoch(EpochClientUrl, archive, log);
            }
            catch (Exception ex)
            {
                log("The Epoch client could not be downloaded. " + ex.Message);
                TryDelete(archive);
                return null;
            }

            if (!EpochArchiveReady(archive))
            {
                log("The Epoch download was not the client archive.");
                TryDelete(archive);
                return null;
            }

            return archive;
        }

        static void DownloadEpoch(string url, string destination, Action<string> log)
        {
            string part = destination + ".part";
            TryDelete(part);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "Mozilla/5.0";
            request.Timeout = 120000;
            request.ReadWriteTimeout = 300000;
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (Stream input = response.GetResponseStream())
                using (var output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (response.StatusCode != HttpStatusCode.OK || input == null)
                        throw new InvalidOperationException("Download returned " + ((int)response.StatusCode).ToString());
                    byte[] buffer = new byte[262144];
                    long total = 0;
                    long nextLog = 256L * 1024L * 1024L;
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                        total += read;
                        if (total >= nextLog)
                        {
                            log("Epoch client download " + (total / (1024L * 1024L)).ToString() + " MB.");
                            nextLog += 256L * 1024L * 1024L;
                        }
                    }
                    if (response.ContentLength > 0 && total != response.ContentLength)
                        throw new InvalidOperationException("The download stopped early.");
                    if (total < EpochMinimumBytes)
                        throw new InvalidOperationException("The download was not the Epoch client.");
                }
            }
            catch
            {
                TryDelete(part);
                throw;
            }

            TryDelete(destination);
            File.Move(part, destination);
        }

        static bool ExtractEpoch(string seven, string archive, string destination)
        {
            if (!ExtractEpochOnce(seven, archive, destination, true) && !PboExists(destination, "dayz_code.pbo"))
                ExtractEpochOnce(seven, archive, destination, false);
            return PboExists(destination, "dayz_code.pbo");
        }

        static bool ExtractEpochOnce(string seven, string archive, string destination, bool password)
        {
            try
            {
                if (Directory.Exists(destination))
                    Directory.Delete(destination, true);
            }
            catch (Exception)
            {
            }
            Directory.CreateDirectory(destination);
            string args = "x -y";
            if (password)
                args += " -p" + EpochArchivePassword;
            args += " -o\"" + destination + "\" \"" + archive + "\"";
            int code = Run(seven, args, null, 2700000, false);
            return code == 0 || code == 1;
        }

        static bool PboExists(string root, string name)
        {
            return FindNamed(root, name) != null;
        }

        static string FindNamed(string root, string name)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
                return null;
            try
            {
                foreach (string file in Directory.GetFiles(root, name, SearchOption.AllDirectories))
                    return file;
            }
            catch (Exception)
            {
            }
            return null;
        }

        static string ModRoot(string pbo)
        {
            if (string.IsNullOrEmpty(pbo))
                return null;
            DirectoryInfo addons = Directory.GetParent(pbo);
            if (addons == null || addons.Parent == null)
                return null;
            return addons.Parent.FullName;
        }

        static void CopyEpochKey(string modRoot, string gameFolder, Action<string> log)
        {
            string keys = Path.Combine(gameFolder, "Keys");
            Directory.CreateDirectory(keys);
            string destination = Path.Combine(keys, "DayZEpoch1071.bikey");
            if (!File.Exists(destination))
            {
                string key = FindNamed(modRoot, "DayZEpoch1071.bikey");
                if (key == null)
                    key = FindNamed(Path.Combine(CacheFolder(), "stock-epoch-unpack"), "DayZEpoch1071.bikey");
                if (key == null)
                {
                    try
                    {
                        key = DownloadChanged(
                            DgoBase + "Keys/DayZEpoch1071.bikey",
                            Path.Combine(CacheFolder(), "DayZEpoch1071.bikey"),
                            100L,
                            "DayZEpoch1071.bikey",
                            log);
                    }
                    catch (Exception ex)
                    {
                        log("Could not download DayZEpoch1071.bikey. " + ex.Message);
                    }
                }
                if (key != null && File.Exists(key))
                {
                    File.Copy(key, destination, true);
                    log("Copied DayZEpoch1071.bikey into Keys.");
                }
            }

            CopyIfMissing(Path.Combine(gameFolder, "Expansion", "Keys", "bi2.bikey"), Path.Combine(keys, "bi2.bikey"), log);
            string arma2 = InstallLayout.Find() == null ? null : InstallLayout.Find().Arma2;
            if (!string.IsNullOrEmpty(arma2))
                CopyIfMissing(Path.Combine(arma2, "Keys", "bi2.bikey"), Path.Combine(keys, "bi2.bikey"), log);
            CopyIfMissing(Path.Combine(gameFolder, "@DayZ", "Keys", "DayZ_1.9.0.bikey"), Path.Combine(keys, "DayZ_1.9.0.bikey"), log);
        }

        static void CopyIfMissing(string source, string destination, Action<string> log)
        {
            if (string.IsNullOrEmpty(source) || !File.Exists(source) || File.Exists(destination))
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(source, destination);
            log("Copied " + Path.GetFileName(destination) + " into Keys.");
        }

        static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        static void WriteLauncher(InstallLayout layout, bool epoch, Action<string> log)
        {
            string folder = layout.LaunchFolder() ?? layout.Arrowhead;
            WriteGameShortcut(folder, "DayZ Mod", ModArgument(layout), AppId, log);
            if (epoch)
            {
                UseLauncherMod(layout, true, log);
                WriteGameShortcut(folder, "DayZ Epoch", EpochModArgument(layout), EpochAppId, log);
            }
        }

        static void UseLauncherMod(InstallLayout layout, bool epoch, Action<string> log)
        {
            string folder = layout.LaunchFolder() ?? layout.Arrowhead;
            if (string.IsNullOrEmpty(folder))
                return;
            string token = epoch ? "@DayZ_Epoch" : (InstallLayout.DayzToken(folder) ?? "@DayZ");
            string modFolder = Path.Combine(folder, token);
            if (!Directory.Exists(modFolder))
                return;
            string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ArmA 2", "ArmA2OA.cfg");
            if (!File.Exists(cfg))
                return;
            try
            {
                string text = File.ReadAllText(cfg);
                string updated = LauncherModText(text, token, modFolder);
                if (updated == text)
                    return;
                File.WriteAllText(cfg, updated, PlainText);
                log("The Arma 2 mod launcher will load " + token + ".");
            }
            catch (Exception ex)
            {
                log("Could not update the Arma 2 mod launcher list: " + ex.Message);
            }
        }

        static string LauncherModText(string text, string token, string modFolder)
        {
            string other = token.Equals("@DayZ_Epoch", StringComparison.OrdinalIgnoreCase) ? "@DayZ" : "@DayZ_Epoch";
            string name = token.Equals("@DayZ_Epoch", StringComparison.OrdinalIgnoreCase) ? "DayZ Epoch" : "ArmA 2: DayZ Mod";
            string otherName = token.Equals("@DayZ_Epoch", StringComparison.OrdinalIgnoreCase) ? "ArmA 2: DayZ Mod" : "DayZ Epoch";
            string updated = text.Replace("dir=\"" + other + "\";", "dir=\"" + token + "\";");
            updated = updated.Replace("name=\"" + otherName + "\";", "name=\"" + name + "\";");
            string fullPath = "fullPath=\"" + modFolder + "\";";
            updated = Regex.Replace(
                updated,
                "fullPath=\"[^\"]*\\\\" + Regex.Escape(other) + "\";",
                fullPath.Replace("$", "$$"),
                RegexOptions.IgnoreCase);
            return updated;
        }

        static void WriteGameShortcut(string folder, string title, string modArgument, string appId, Action<string> log)
        {
            string cmdPath = Path.Combine(folder, title + ".cmd");
            string scriptPath = Path.Combine(folder, title + ".launcher.ps1");
            bool epochShortcut = title == "DayZ Epoch";
            string token = epochShortcut ? "@DayZ_Epoch" : (InstallLayout.DayzToken(folder) ?? "@DayZ");
            string other = epochShortcut ? (InstallLayout.DayzToken(folder) ?? "@DayZ") : "@DayZ_Epoch";
            string modName = epochShortcut ? "DayZ Epoch" : "ArmA 2: DayZ Mod";
            string otherName = epochShortcut ? "ArmA 2: DayZ Mod" : "DayZ Epoch";
            string modFolder = Path.Combine(folder, token);
            string script = CorepatchLaunchScript(epochShortcut)
                + "$cfg = Join-Path $env:USERPROFILE 'Documents\\ArmA 2\\ArmA2OA.cfg'\r\n"
                + "if (Test-Path -LiteralPath $cfg) {\r\n"
                + "$t = [IO.File]::ReadAllText($cfg)\r\n"
                + "$n = $t.Replace('dir=\"" + other + "\";', 'dir=\"" + token + "\";').Replace('name=\"" + otherName + "\";', 'name=\"" + modName + "\";')\r\n"
                + "$n = [regex]::Replace($n, 'fullPath=\"[^\"]*\\\\" + other + "\";', 'fullPath=\"" + modFolder + "\";')\r\n"
                + "if ($n -ne $t) { [IO.File]::WriteAllText($cfg, $n) }\r\n"
                + "}\r\n";
            File.WriteAllText(scriptPath, script, PlainText);
            string cmd = "@echo off\r\n"
                + "cd /d \"%~dp0\"\r\n"
                + "powershell -NoProfile -WindowStyle Hidden -File \"%~dp0" + title + ".launcher.ps1\"\r\n"
                + "if errorlevel 1 exit /b 1\r\n"
                + "<nul set /p=" + appId + ">steam_appid.txt\r\n"
                + "start \"\" \"%~dp0ArmA2OA_BE.exe\" " + LaunchArguments(modArgument) + "\r\n";
            File.WriteAllText(cmdPath, cmd, PlainText);

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcut = Path.Combine(desktop, title + ".lnk");
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object link = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcut });
            Type linkType = link.GetType();
            linkType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { cmdPath });
            linkType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { folder });
            linkType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { title });
            string icon = InstallLayout.FindFile(folder, "ArmA2OA.exe");
            if (icon != null)
                linkType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { icon + ",0" });
            linkType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, link, null);
            string memory = PlentyOfMemory() ? " It asks the game to use 2047 MB." : "";
            string lists = title == "DayZ Epoch" ? " It lists Epoch servers." : " It lists DayZ Mod servers.";
            log("Created a " + title + " shortcut on the desktop." + lists + memory);
        }

        static string CorepatchLaunchScript(bool epoch)
        {
            string move = epoch
                ? "function Move-CorepatchFile($src, $dst) {\r\n"
                    + "  if (-not (Test-Path -LiteralPath $src)) { return }\r\n"
                    + "  $dir = Split-Path -Parent $dst\r\n"
                    + "  if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }\r\n"
                    + "  if (Test-Path -LiteralPath $dst) {\r\n"
                    + "    $srcHash = (Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash\r\n"
                    + "    $dstHash = (Get-FileHash -LiteralPath $dst -Algorithm SHA256).Hash\r\n"
                    + "    if ($srcHash -eq $dstHash) { return }\r\n"
                    + "    Copy-Item -LiteralPath $src -Destination $dst -Force\r\n"
                    + "    return\r\n"
                    + "  }\r\n"
                    + "  Move-Item -LiteralPath $src -Destination $dst\r\n"
                    + "}\r\n"
                    + "$oa = Split-Path -Parent $MyInvocation.MyCommand.Path\r\n"
                    + "$a2 = Join-Path (Split-Path -Parent $oa) 'Arma 2'\r\n"
                    + "$oaLive = Join-Path $oa 'Expansion\\Addons'\r\n"
                    + "$oaBackup = Join-Path $oa 'dayzmod-patcher-backup\\Expansion\\Addons'\r\n"
                    + "foreach ($name in @('corepatch.pbo','corepatch.pbo.bi.bisign','corepatch.pbo.bi2.bisign','corepatch2.pbo','corepatch2.pbo.bi.bisign','corepatch2.pbo.bi2.bisign')) {\r\n"
                    + "  Move-CorepatchFile (Join-Path $oaBackup $name) (Join-Path $oaLive $name)\r\n"
                    + "  Move-CorepatchFile (Join-Path $oaBackup ($name + '.bak')) (Join-Path $oaLive $name)\r\n"
                    + "}\r\n"
                    + "$a2Live = Join-Path $a2 'AddOns'\r\n"
                    + "$a2Backup = Join-Path $a2 'dayzmod-patcher-backup\\Addons'\r\n"
                    + "foreach ($name in @('corepatch_a2.pbo','corepatch_a2.pbo.bi.bisign','corepatch_a2.pbo.bi2.bisign')) {\r\n"
                    + "  Move-CorepatchFile (Join-Path $a2Backup $name) (Join-Path $a2Live $name)\r\n"
                    + "  Move-CorepatchFile (Join-Path $a2Backup ($name + '.bak')) (Join-Path $a2Live $name)\r\n"
                    + "  Move-CorepatchFile (Join-Path $a2 $name) (Join-Path $a2Live $name)\r\n"
                    + "}\r\n"
                    + "if (-not (Test-Path -LiteralPath (Join-Path $oaLive 'corepatch.pbo'))) { exit 1 }\r\n"
                    + "if (-not (Test-Path -LiteralPath (Join-Path $oaLive 'corepatch.pbo.bi.bisign')) -and -not (Test-Path -LiteralPath (Join-Path $oaLive 'corepatch.pbo.bi2.bisign'))) { exit 1 }\r\n"
                    + "$a2Pbo = Join-Path $a2Live 'corepatch_a2.pbo'\r\n"
                    + "if (-not (Test-Path -LiteralPath $a2Pbo)) { $a2Pbo = Join-Path $a2 'corepatch_a2.pbo' }\r\n"
                    + "if ((Test-Path -LiteralPath $a2Pbo) -and -not (Test-Path -LiteralPath ($a2Pbo + '.bi.bisign')) -and -not (Test-Path -LiteralPath ($a2Pbo + '.bi2.bisign'))) { exit 1 }\r\n"
                : "$ErrorActionPreference = 'Stop'\r\n"
                    + "if (Get-Process -Name ArmA2OA,ArmA2OA_BE,arma2 -ErrorAction SilentlyContinue) { exit 1 }\r\n"
                    + "function Move-CorepatchAside($live, $backup) {\r\n"
                    + "  if (Test-Path -LiteralPath $live) {\r\n"
                    + "    $dir = Split-Path -Parent $backup\r\n"
                    + "    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }\r\n"
                    + "    if (Test-Path -LiteralPath $backup) { $backup = $backup + '.bak' }\r\n"
                    + "    Move-Item -LiteralPath $live -Destination $backup\r\n"
                    + "  }\r\n"
                    + "}\r\n"
                    + "$oa = Split-Path -Parent $MyInvocation.MyCommand.Path\r\n"
                    + "$a2 = Join-Path (Split-Path -Parent $oa) 'Arma 2'\r\n"
                    + "$oaLive = Join-Path $oa 'Expansion\\Addons'\r\n"
                    + "$oaBackup = Join-Path $oa 'dayzmod-patcher-backup\\Expansion\\Addons'\r\n"
                    + "foreach ($name in @('corepatch.pbo','corepatch.pbo.bi.bisign','corepatch.pbo.bi2.bisign','corepatch2.pbo','corepatch2.pbo.bi.bisign','corepatch2.pbo.bi2.bisign')) {\r\n"
                    + "  Move-CorepatchAside (Join-Path $oaLive $name) (Join-Path $oaBackup $name)\r\n"
                    + "}\r\n"
                    + "$a2Live = Join-Path $a2 'AddOns'\r\n"
                    + "$a2Backup = Join-Path $a2 'dayzmod-patcher-backup\\Addons'\r\n"
                    + "foreach ($name in @('corepatch_a2.pbo','corepatch_a2.pbo.bi.bisign','corepatch_a2.pbo.bi2.bisign')) {\r\n"
                    + "  Move-CorepatchAside (Join-Path $a2Live $name) (Join-Path $a2Backup $name)\r\n"
                    + "  Move-CorepatchAside (Join-Path $a2 $name) (Join-Path $a2Backup $name)\r\n"
                    + "}\r\n"
                    + "if (Test-Path -LiteralPath (Join-Path $oaLive 'corepatch.pbo')) { exit 1 }\r\n"
                    + "if (Test-Path -LiteralPath (Join-Path $a2Live 'corepatch_a2.pbo')) { exit 1 }\r\n"
                    + "if (Test-Path -LiteralPath (Join-Path $a2 'corepatch_a2.pbo')) { exit 1 }\r\n";
            return move;
        }

        static string LaunchArguments(string modArgument)
        {
            string args = "0 0 \"" + modArgument + "\" -nosplash -skipIntro";
            if (PlentyOfMemory())
                args += " -maxMem=2047";
            return args;
        }

        static string EpochModArgument(InstallLayout layout)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(layout.Arma2))
                parts.Add(layout.Arma2);
            parts.Add("Expansion");
            parts.Add("ca");
            parts.Add("@DayZ_Epoch");
            return "-mod=" + string.Join(";", parts.ToArray());
        }

        static bool PlentyOfMemory()
        {
            try
            {
                var status = new MemoryStatusEx();
                status.dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));
                if (!GlobalMemoryStatusEx(ref status))
                    return true;
                return status.ullTotalPhys >= 4ul * 1024ul * 1024ul * 1024ul;
            }
            catch (Exception)
            {
                return true;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatusEx
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

        static string ModArgument(InstallLayout layout)
        {
            string folder = layout.LaunchFolder() ?? layout.Arrowhead;
            string token = InstallLayout.DayzToken(folder) ?? InstallLayout.DayzToken(layout.Arrowhead) ?? "@dayz";
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(layout.Arma2))
                parts.Add(layout.Arma2);
            parts.Add("Expansion");
            parts.Add("ca");
            parts.Add(token);
            return "-mod=" + string.Join(";", parts.ToArray());
        }

        static void EnsureSteamApi(InstallLayout layout, Action<string> log)
        {
            string source = InstallLayout.FindFile(layout.Arrowhead, "steam_api.dll");
            if (source == null && layout.Arma2 != null)
                source = InstallLayout.FindFile(layout.Arma2, "steam_api.dll");
            if (source == null)
            {
                log("steam_api.dll is missing. Verify Operation Arrowhead in Steam. This game does not use a file named steam32.dll.");
                return;
            }

            var folders = new List<string>();
            if (!string.IsNullOrEmpty(layout.Arrowhead))
                folders.Add(layout.Arrowhead);
            if (!string.IsNullOrEmpty(layout.SteamDayzFolder) && Directory.Exists(layout.SteamDayzFolder))
                folders.Add(layout.SteamDayzFolder);
            foreach (string folder in folders)
            {
                if (InstallLayout.HasFile(folder, "steam_api.dll"))
                    continue;
                if (SamePath(folder, Path.GetDirectoryName(source)))
                    continue;
                File.Copy(source, Path.Combine(folder, "steam_api.dll"), false);
                log("Copied steam_api.dll into " + folder + ". That is the 32-bit library the game uses to reach Steam.");
            }
        }

        static string SteamApiStatus(InstallLayout layout)
        {
            string launch = layout.LaunchFolder();
            if (InstallLayout.HasFile(launch, "steam_api.dll"))
                return "steam_api.dll is in the launch folder. That 32-bit library talks to Steam. This game does not use steam32.dll.";
            if (InstallLayout.HasFile(layout.Arrowhead, "steam_api.dll"))
                return "steam_api.dll is missing from the folder Steam launches. DGO Epoch copies it from Operation Arrowhead.";
            return "steam_api.dll is missing. Verify Operation Arrowhead in Steam. Do not download a replacement named steam32.dll.";
        }

        static string SteamClientStatus(InstallLayout layout)
        {
            string client = SteamClientPath(layout);
            if (client != null && File.Exists(client))
                return "Steam's 32-bit steamclient.dll is installed. Play waits for Steam to publish that path.";
            return "Steam's 32-bit steamclient.dll is missing. Restart Steam, or reinstall the Steam client. The game cannot use steamclient64.dll.";
        }

        static string SteamClientPath(InstallLayout layout)
        {
            if (string.IsNullOrEmpty(layout.SteamExe))
                return null;
            return Path.Combine(Path.GetDirectoryName(layout.SteamExe), "steamclient.dll");
        }

        static void MoveRootAddons(InstallLayout layout, Action<string> log)
        {
            string addons = RootAddons(layout.Arrowhead);
            if (addons == null)
                return;
            try
            {
                string backup = Path.Combine(layout.Arrowhead, "dayzmod-patcher-backup", Path.GetFileName(addons));
                if (Directory.Exists(backup))
                    backup = backup + "-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                Directory.Move(addons, backup);
                log("Moved the extra AddOns folder out of Operation Arrowhead. It is in dayzmod-patcher-backup.");
            }
            catch (Exception ex)
            {
                log("Could not move the extra AddOns folder: " + ex.Message);
            }
        }

        static string RootAddons(string arrowhead)
        {
            if (string.IsNullOrEmpty(arrowhead) || !Directory.Exists(arrowhead))
                return null;
            foreach (string dir in Directory.GetDirectories(arrowhead))
            {
                if (string.Equals(Path.GetFileName(dir), "AddOns", StringComparison.OrdinalIgnoreCase))
                    return dir;
            }
            return null;
        }

        static bool BetaSelected(InstallLayout layout)
        {
            string[] apps = { "33910", "33930", "224580" };
            foreach (string app in apps)
            {
                if (BetaKey(layout, app))
                    return true;
            }
            return false;
        }

        static bool BetaKey(InstallLayout layout, string appId)
        {
            foreach (string library in layout.Libraries)
            {
                string acf = Path.Combine(library, "steamapps", "appmanifest_" + appId + ".acf");
                if (!File.Exists(acf))
                    continue;
                string text;
                try { text = File.ReadAllText(acf); }
                catch (Exception) { return false; }
                int key = text.IndexOf("BetaKey", StringComparison.OrdinalIgnoreCase);
                if (key < 0)
                    return false;
                int keyEnd = text.IndexOf('"', key);
                if (keyEnd < 0)
                    return false;
                int valueStart = text.IndexOf('"', keyEnd + 1);
                if (valueStart < 0)
                    return false;
                int valueEnd = text.IndexOf('"', valueStart + 1);
                if (valueEnd < 0)
                    return false;
                string value = text.Substring(valueStart + 1, valueEnd - valueStart - 1).Trim();
                if (value.Length == 0)
                    return false;
                if (value.Equals("public", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("none", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("default", StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }
            return false;
        }

        static void EnsureSteam(InstallLayout layout, Action<string> log)
        {
            if (Process.GetProcessesByName("steam").Length == 0 && !string.IsNullOrEmpty(layout.SteamExe))
            {
                log("Starting Steam.");
                Process.Start(new ProcessStartInfo
                {
                    FileName = layout.SteamExe,
                    UseShellExecute = true
                });
            }

            bool logged = false;
            var wait = Stopwatch.StartNew();
            while (wait.Elapsed.TotalSeconds < 40)
            {
                if (RepairSteamClientDll(layout) && !logged)
                {
                    logged = true;
                    log("Pointed Steam's 32-bit library entry at steamclient.dll.");
                }
                if (SteamClientReady())
                    return;
                System.Threading.Thread.Sleep(500);
            }
            log("Steam did not publish its 32-bit steamclient.dll. If the game drops with Session lost, wait for Steam to finish opening and press Play again.");
        }

        static bool RepairSteamClientDll(InstallLayout layout)
        {
            string client = SteamClientPath(layout);
            if (client == null || !File.Exists(client))
                return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Valve\Steam\ActiveProcess"))
                {
                    if (key == null)
                        return false;
                    string current = key.GetValue("SteamClientDll") as string;
                    if (!string.IsNullOrEmpty(current) && File.Exists(current)
                        && current.IndexOf("steamclient64", StringComparison.OrdinalIgnoreCase) < 0)
                        return false;
                    key.SetValue("SteamClientDll", client);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        static bool SteamClientReady()
        {
            if (Process.GetProcessesByName("steam").Length == 0)
                return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\ActiveProcess"))
                {
                    if (key == null)
                        return false;
                    object pidValue = key.GetValue("pid");
                    int pid = pidValue is int ? (int)pidValue : 0;
                    if (pid <= 0)
                        return false;
                    string dll = key.GetValue("SteamClientDll") as string;
                    return !string.IsNullOrEmpty(dll) && File.Exists(dll)
                        && dll.IndexOf("steamclient64", StringComparison.OrdinalIgnoreCase) < 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        static bool HasProfile()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return Directory.Exists(Path.Combine(docs, "ArmA 2"))
                || Directory.Exists(Path.Combine(docs, "ArmA 2 Other Profiles"));
        }

        static bool HasOaProfile()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] names = { "ArmA 2 OA", "Arma 2 OA", "ArmA 2 Operation Arrowhead" };
            foreach (string name in names)
            {
                if (Directory.Exists(Path.Combine(docs, name)) || Directory.Exists(Path.Combine(local, name)))
                    return true;
            }
            return false;
        }

        static int WindowsBuild()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key == null)
                        return 0;
                    int build;
                    int.TryParse(Convert.ToString(key.GetValue("CurrentBuild")), out build);
                    return build;
                }
            }
            catch (Exception)
            {
                return 0;
            }
        }

        static string CacheFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DayZModClassicPatcher");
            Directory.CreateDirectory(folder);
            return folder;
        }

        static void Download(string url, string destination)
        {
            Download(url, destination, "DayZModClassicPatcher");
        }

        static void Download(string url, string destination, string userAgent)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var client = new WebClient())
            {
                client.Headers["User-Agent"] = userAgent;
                client.DownloadFile(url, destination);
            }
        }

        static bool IsUnder(string path, string root)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root))
                return false;
            string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullPath = Path.GetFullPath(path);
            return fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase);
        }

        static int Run(string file, string arguments)
        {
            return Run(file, arguments, null, 120000, false);
        }

        static int Run(string file, string arguments, string workingDirectory, int timeoutMs)
        {
            return Run(file, arguments, workingDirectory, timeoutMs, false);
        }

        static int Run(string file, string arguments, string workingDirectory, int timeoutMs, bool shell)
        {
            var info = new ProcessStartInfo
            {
                FileName = file,
                Arguments = arguments,
                UseShellExecute = shell,
                CreateNoWindow = !shell
            };
            if (!string.IsNullOrEmpty(workingDirectory))
                info.WorkingDirectory = workingDirectory;
            using (Process process = Process.Start(info))
            {
                if (timeoutMs < 0)
                {
                    process.WaitForExit();
                    return process.ExitCode;
                }
                if (!process.WaitForExit(timeoutMs))
                    return -1;
                return process.ExitCode;
            }
        }

        static bool SamePath(string left, string right)
        {
            if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
                return false;
            return string.Equals(Path.GetFullPath(left).TrimEnd('\\'), Path.GetFullPath(right).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
    }
}
