using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace DayZModClassicPatcher
{
    internal static class PatchUpdate
    {
        const string LatestApi = "https://api.github.com/repos/Darth9292/DayZMod-Classic-Patcher/releases/latest";
        const string AssetName = "DayZModClassicPatcher.exe";
        const long MinimumBytes = 20000000L;

        internal static string DisplayVersion
        {
            get
            {
                string version = FileVersionInfo.GetVersionInfo(Application.ExecutablePath).FileVersion ?? "0";
                if (version.EndsWith(".0"))
                    version = version.Substring(0, version.Length - 2);
                return version;
            }
        }

        internal sealed class Offer
        {
            internal string Tag;
            internal string Url;
            internal long Size;
            internal string Hash;
        }

        internal static Offer FindNewer()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(LatestApi);
            request.Method = "GET";
            request.UserAgent = "DayZModClassicPatcher";
            request.Accept = "application/vnd.github+json";
            request.Timeout = 20000;
            request.ReadWriteTimeout = 20000;
            string body;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                body = reader.ReadToEnd();

            var serializer = new JavaScriptSerializer();
            var root = serializer.Deserialize<Dictionary<string, object>>(body);
            string tag = root["tag_name"] as string;
            var assets = root["assets"] as ArrayList;
            if (string.IsNullOrWhiteSpace(tag) || assets == null)
                throw new InvalidOperationException("The latest patcher release did not include a download.");

            string url = null;
            long size = 0;
            string hash = null;
            foreach (object item in assets)
            {
                var asset = item as Dictionary<string, object>;
                if (asset == null)
                    continue;
                if (!string.Equals(asset["name"] as string, AssetName, StringComparison.OrdinalIgnoreCase))
                    continue;
                url = asset["browser_download_url"] as string;
                size = AsLong(asset.ContainsKey("size") ? asset["size"] : null);
                hash = DigestHash(asset.ContainsKey("digest") ? asset["digest"] as string : null);
                break;
            }

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("The latest patcher release did not include " + AssetName + ".");
            Uri parsed;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed) || parsed.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("The patcher download address was not accepted.");
            if (!string.Equals(parsed.Host, "github.com", StringComparison.OrdinalIgnoreCase)
                && !parsed.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The patcher download address was not accepted.");

            if (string.IsNullOrWhiteSpace(hash))
                throw new InvalidOperationException("The latest patcher release did not include a GitHub hash.");

            string local = FileVersionInfo.GetVersionInfo(Application.ExecutablePath).FileVersion;
            if (!IsNewer(tag, local))
                return null;
            return new Offer { Tag = tag, Url = url, Size = size, Hash = hash };
        }

        internal static string Download(Offer offer)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DayZModClassicPatcher", "update");
            Directory.CreateDirectory(folder);
            string destination = Path.Combine(folder, AssetName);
            string part = destination + ".part";
            TryDelete(part);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(offer.Url);
            request.UserAgent = "DayZModClassicPatcher";
            request.Timeout = 120000;
            request.ReadWriteTimeout = 300000;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (var output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                if (response.StatusCode != HttpStatusCode.OK || input == null)
                    throw new InvalidOperationException("The patcher download returned " + ((int)response.StatusCode).ToString() + ".");
                byte[] buffer = new byte[262144];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    output.Write(buffer, 0, read);
            }

            var info = new FileInfo(part);
            if (info.Length < MinimumBytes || (offer.Size > 0 && info.Length != offer.Size))
            {
                TryDelete(part);
                throw new InvalidOperationException("The patcher download was incomplete.");
            }

            using (FileStream stream = File.OpenRead(part))
            {
                byte[] magic = new byte[2];
                if (stream.Read(magic, 0, 2) != 2 || magic[0] != (byte)'M' || magic[1] != (byte)'Z')
                {
                    TryDelete(part);
                    throw new InvalidOperationException("The patcher download was not the program.");
                }
            }

            string downloaded = FileVersionInfo.GetVersionInfo(part).FileVersion;
            if (!SameVersion(offer.Tag, downloaded))
            {
                TryDelete(part);
                throw new InvalidOperationException("The downloaded patcher was " + (downloaded ?? "unversioned") + " instead of " + offer.Tag + ".");
            }

            if (string.IsNullOrEmpty(offer.Hash) || !string.Equals(Sha256File(part), offer.Hash, StringComparison.OrdinalIgnoreCase))
            {
                TryDelete(part);
                throw new InvalidOperationException("The downloaded patcher did not match the GitHub release hash.");
            }

            TryDelete(destination);
            File.Move(part, destination);
            return destination;
        }

        internal static void StartReplace(string downloaded)
        {
            string destination = Application.ExecutablePath;
            int pid = Process.GetCurrentProcess().Id;
            var start = new ProcessStartInfo
            {
                FileName = downloaded,
                Arguments = "--apply-update " + pid.ToString() + " \"" + destination.Replace("\"", string.Empty) + "\"",
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(downloaded)
            };
            Process.Start(start);
        }

        internal static void Apply(string pidText, string destination)
        {
            int pid;
            if (!int.TryParse(pidText, out pid) || string.IsNullOrWhiteSpace(destination))
                return;
            try
            {
                using (Process process = Process.GetProcessById(pid))
                    process.WaitForExit(120000);
            }
            catch (ArgumentException)
            {
            }

            string source = Application.ExecutablePath;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                try
                {
                    File.Copy(source, destination, true);
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = destination,
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(destination)
                    });
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(250);
                }
                catch (UnauthorizedAccessException)
                {
                    Thread.Sleep(250);
                }
            }

            MessageBox.Show(
                "The new patcher was downloaded, but it could not replace\n" + destination + "\n\nThe new copy is here:\n" + source,
                "DayZ Classic Patcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        static bool SameVersion(string tag, string fileVersion)
        {
            return !IsNewer(tag, fileVersion) && !IsNewer(fileVersion, tag);
        }

        static bool IsNewer(string remoteTag, string localVersion)
        {
            int[] remote = Parts(remoteTag);
            int[] local = Parts(localVersion);
            if (remote == null || local == null)
                return false;
            int count = Math.Max(remote.Length, local.Length);
            for (int i = 0; i < count; i++)
            {
                int remotePart = i < remote.Length ? remote[i] : 0;
                int localPart = i < local.Length ? local[i] : 0;
                if (remotePart != localPart)
                    return remotePart > localPart;
            }

            return false;
        }

        static int[] Parts(string version)
        {
            string text = (version ?? string.Empty).Trim();
            if (text.Length > 0 && (text[0] == 'v' || text[0] == 'V'))
                text = text.Substring(1);
            if (text.Length == 0)
                return null;
            string[] bits = text.Split('.');
            var parts = new int[bits.Length];
            for (int i = 0; i < bits.Length; i++)
            {
                int cut = 0;
                while (cut < bits[i].Length && char.IsDigit(bits[i][cut]))
                    cut++;
                int value;
                if (cut == 0 || !int.TryParse(bits[i].Substring(0, cut), out value))
                    return null;
                parts[i] = value;
            }

            return parts;
        }

        static long AsLong(object value)
        {
            if (value == null)
                return 0;
            if (value is int)
                return (int)value;
            if (value is long)
                return (long)value;
            if (value is decimal)
                return (long)(decimal)value;
            long parsed;
            long.TryParse(Convert.ToString(value), out parsed);
            return parsed;
        }

        static string DigestHash(string digest)
        {
            if (string.IsNullOrWhiteSpace(digest))
                return null;
            string value = digest.Trim();
            if (value.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(7);
            return value.Length == 64 ? value : null;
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
    }
}
