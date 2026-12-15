using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DayZModClassicPatcher
{
    internal sealed class InstallLayout
    {
        public string SteamExe;
        public string Arma2;
        public string Arrowhead;
        public string SteamDayzFolder;
        public List<string> Libraries = new List<string>();

        public static InstallLayout Find()
        {
            var layout = new InstallLayout();
            var libraries = new List<string>();
            AddLibrary(libraries, RegistryValue(@"Software\Valve\Steam", "SteamPath", true));
            AddLibrary(libraries, RegistryValue(@"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", false));
            AddLibrary(libraries, RegistryValue(@"SOFTWARE\Valve\Steam", "InstallPath", false));

            foreach (string library in libraries.ToArray())
                ReadLibraryFolders(library, libraries);

            layout.Libraries = libraries;
            foreach (string library in libraries)
            {
                string common = Path.Combine(library, "steamapps", "common");
                if (!Directory.Exists(common))
                    continue;

                string arma2 = Path.Combine(common, "Arma 2");
                string arrowhead = Path.Combine(common, "Arma 2 Operation Arrowhead");
                string steamDayz = Path.Combine(common, "Arma 2 Operation Arrowhead 224580");

                if (layout.Arma2 == null && HasFile(arma2, "arma2.exe"))
                    layout.Arma2 = arma2;

                bool arrowheadGame = HasFile(arrowhead, "ArmA2OA.exe") || HasFile(arrowhead, "ArmA2OA_BE.exe");
                bool steamDayzGame = HasFile(steamDayz, "ArmA2OA.exe") || HasFile(steamDayz, "ArmA2OA_BE.exe");

                if (layout.Arrowhead == null && arrowheadGame)
                    layout.Arrowhead = arrowhead;
                if (layout.Arrowhead == null && steamDayzGame)
                    layout.Arrowhead = steamDayz;

                if (layout.SteamExe == null)
                {
                    string steam = Path.Combine(library, "steam.exe");
                    if (File.Exists(steam))
                        layout.SteamExe = steam;
                }
            }

            if (layout.SteamExe == null)
            {
                string path = RegistryValue(@"Software\Valve\Steam", "SteamPath", true);
                if (!string.IsNullOrEmpty(path))
                {
                    string steam = Path.Combine(path, "steam.exe");
                    if (File.Exists(steam))
                        layout.SteamExe = steam;
                }
            }

            if (layout.Arrowhead != null)
            {
                layout.SteamDayzFolder = Path.Combine(
                    Path.GetDirectoryName(layout.Arrowhead),
                    "Arma 2 Operation Arrowhead 224580");
            }

            return layout;
        }

        public string LaunchFolder()
        {
            if (!string.IsNullOrEmpty(SteamDayzFolder) && Directory.Exists(SteamDayzFolder)
                && (HasFile(SteamDayzFolder, "ArmA2OA_BE.exe") || HasFile(SteamDayzFolder, "ArmA2OA.exe")))
                return SteamDayzFolder;
            return Arrowhead;
        }

        public static string DayzToken(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return null;
            foreach (string dir in Directory.GetDirectories(folder))
            {
                if (string.Equals(Path.GetFileName(dir), "@dayz", StringComparison.OrdinalIgnoreCase))
                    return Path.GetFileName(dir);
            }
            return null;
        }

        public static bool HasFile(string folder, string name)
        {
            return FindFile(folder, name) != null;
        }

        public static string FindFile(string folder, string name)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return null;
            foreach (string file in Directory.GetFiles(folder))
            {
                if (string.Equals(Path.GetFileName(file), name, StringComparison.OrdinalIgnoreCase))
                    return file;
            }
            return null;
        }

        public static bool IsReparsePoint(string path)
        {
            return Directory.Exists(path)
                && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }

        static void AddLibrary(List<string> libraries, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            try
            {
                path = Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return;
            }
            foreach (string existing in libraries)
            {
                if (string.Equals(existing, path, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            libraries.Add(path);
        }

        static void ReadLibraryFolders(string steam, List<string> libraries)
        {
            string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf))
                return;
            string text;
            try
            {
                text = File.ReadAllText(vdf);
            }
            catch (Exception)
            {
                return;
            }
            foreach (Match match in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                AddLibrary(libraries, Unescape(match.Groups[1].Value));
            foreach (Match match in Regex.Matches(text, "\"\\d+\"\\s+\"([A-Za-z]:[^\"]+)\""))
                AddLibrary(libraries, Unescape(match.Groups[1].Value));
        }

        static string Unescape(string path)
        {
            return path.Replace("\\\\", "\\");
        }

        static string RegistryValue(string subkey, string name, bool currentUser)
        {
            try
            {
                using (RegistryKey root = currentUser ? Registry.CurrentUser : Registry.LocalMachine)
                using (RegistryKey key = root.OpenSubKey(subkey))
                {
                    return key == null ? null : key.GetValue(name) as string;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
