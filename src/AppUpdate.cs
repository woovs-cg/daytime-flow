using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Text.RegularExpressions;

namespace GradientWallpaper
{
    internal sealed class AppUpdate
    {
        private const string Repo = "woovs-cg/daytime-flow";
        public const string ProjectUrl = "https://github.com/" + Repo;
        private const string AssetName = "DaytimeFlow.exe";
        private const string Endpoint = "https://api.github.com/repos/" + Repo + "/releases/latest";
        private const int MaxBytes = 32 * 1024 * 1024;
        public static readonly Version Current = Normalize(Assembly.GetExecutingAssembly().GetName().Version);
        public readonly Version Version;
        private readonly Asset asset;
        private readonly string notes;

        [DataContract]
        private sealed class Release
        {
            [DataMember] public string body { get; set; }
            [DataMember] public string tag_name { get; set; }
            [DataMember] public bool draft { get; set; }
            [DataMember] public bool prerelease { get; set; }
            [DataMember] public Asset[] assets { get; set; }
        }

        [DataContract]
        private sealed class Asset
        {
            [DataMember] public string name { get; set; }
            [DataMember] public string browser_download_url { get; set; }
            [DataMember] public string digest { get; set; }
            [DataMember] public long size { get; set; }
        }

        private AppUpdate(Version version, Asset asset, string notes)
        {
            Version = version;
            this.asset = asset;
            this.notes = notes;
        }

        public string Notes(bool russian)
        {
            string text = (notes ?? "").Replace("\r", "");
            // The project publishes parallel sections. Keep all text for unrecognised layouts.
            var sections = Regex.Split(text, @"(?im)^##[ \t]+(Русский|English)[ \t]*$");
            if (sections.Length >= 5)
            {
                string language = russian ? "Русский" : "English";
                for (int i = 1; i < sections.Length; i += 2)
                    if (String.Equals(language, sections[i], StringComparison.OrdinalIgnoreCase))
                        text = sections[i + 1];
            }
            return PlainText(text);
        }

        internal static string PlainText(string text)
        {
            // Display remote notes as inert text. Never load embedded images or follow supplied links.
            text = Regex.Replace(text, @"!\[[^\]\n]*\]\([^\n)]*\)", "");
            text = Regex.Replace(text, @"\[([^\]\n]+)\]\([^\n)]*\)", "$1");
            text = Regex.Replace(text, @"(?m)^#{1,6} +", "");
            text = Regex.Replace(text, @"(?m)^[-*] +", "• ");
            return text.Replace("**", "").Replace("`", "").Trim();
        }

        private static Version Normalize(Version version)
        {
            return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
        }

        public static AppUpdate Check()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var data = Fetch(new Uri(Endpoint), 1024 * 1024))
                return Parse(data, Current);
        }

        internal static AppUpdate Parse(Stream data, Version current)
        {
            var release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(data);
            if (release == null || String.IsNullOrEmpty(release.tag_name)) throw new InvalidDataException();
            if (release.draft || release.prerelease) return null;
            string tag = release.tag_name;
            Version version;
            if (!Version.TryParse(tag.StartsWith("v") ? tag.Substring(1) : tag, out version) ||
                version.Revision >= 0) throw new InvalidDataException();
            version = Normalize(version);
            if (version <= Normalize(current)) return null;

            string expected = ProjectUrl + "/releases/download/" + tag + "/" + AssetName;
            if (release.assets != null)
                foreach (var item in release.assets)
                    if (item != null && item.name == AssetName && item.browser_download_url == expected &&
                        item.size > 0 && item.size <= MaxBytes && item.digest != null &&
                        item.digest.StartsWith("sha256:", StringComparison.Ordinal) && item.digest.Length == 71)
                        return new AppUpdate(version, item, release.body);
            throw new InvalidDataException();
        }

        private static MemoryStream Fetch(Uri url, int limit)
        {
            for (int hop = 0; hop < 4; hop++)
            {
                var request = (HttpWebRequest)WebRequest.Create(url);
                request.UserAgent = "DaytimeFlow/" + Current;
                request.AllowAutoRedirect = false;
                request.Timeout = request.ReadWriteTimeout = 15000;
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
                    {
                        url = new Uri(url, response.Headers["Location"]);
                        if (url.Scheme != Uri.UriSchemeHttps || !url.IsDefaultPort || url.UserInfo.Length != 0 ||
                            (url.Host != "release-assets.githubusercontent.com" && url.Host != "objects.githubusercontent.com"))
                            throw new InvalidDataException();
                        continue;
                    }
                    if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > limit)
                        throw new InvalidDataException();
                    var result = new MemoryStream();
                    using (Stream input = response.GetResponseStream())
                    {
                        byte[] buffer = new byte[32768];
                        int count;
                        while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (result.Length + count > limit) throw new InvalidDataException();
                            result.Write(buffer, 0, count);
                        }
                    }
                    result.Position = 0;
                    return result;
                }
            }
            throw new InvalidDataException();
        }

        public byte[] Download()
        {
            using (var data = Fetch(new Uri(asset.browser_download_url), (int)asset.size))
            {
                Verify(data);
                return data.ToArray();
            }
        }

        private void Verify(Stream data)
        {
            using (var sha = SHA256.Create())
            {
                string digest = "sha256:" + BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
                if (data.Length != asset.size || !String.Equals(digest, asset.digest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
            }
        }

        // Windows permits renaming the running image. Keep its original path for startup shortcuts.
        public void Install(byte[] bytes, bool inTray)
        {
            string path = Assembly.GetExecutingAssembly().Location;
            string id = Guid.NewGuid().ToString("N");
            string staged = path + "." + id + ".tmp";
            string backup = path + "." + Current + "." + id + ".bak";
            var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write);
            try
            {
                using (output) output.Write(bytes, 0, bytes.Length);
                using (var stream = File.OpenRead(staged)) Verify(stream);
                if (Normalize(AssemblyName.GetAssemblyName(staged).Version) != Version)
                    throw new InvalidDataException();
                File.Move(path, backup);
                bool moved = false;
                try
                {
                    File.Move(staged, path);
                    moved = true;
                    using (var guard = File.OpenRead(path))
                    {
                        Verify(guard);
                        Restart(path, id, inTray);
                    }
                }
                catch
                {
                    if (moved) File.Move(path, staged);
                    File.Move(backup, path);
                    throw;
                }
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }

        private static string Signal(string id) { return @"Local\DaytimeFlow.Update." + id; }

        private static void Restart(string path, string id, bool inTray)
        {
            using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Signal(id)))
            using (var child = Process.Start(new ProcessStartInfo(path, "--updated " + id + (inTray ? " --tray" : ""))
                { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) }))
            {
                var timeout = Stopwatch.StartNew();
                while (!ready.WaitOne(100))
                    if (child.HasExited || timeout.ElapsedMilliseconds >= 8000) throw new TimeoutException();
            }
        }

        // The new process signals successful startup before waiting for the old instance's mutex.
        public static bool Acknowledge(string[] args)
        {
            Guid id;
            if (args.Length < 2 || args[0] != "--updated" || !Guid.TryParseExact(args[1], "N", out id)) return false;
            EventWaitHandle ready;
            if (!EventWaitHandle.TryOpenExisting(Signal(args[1]), out ready)) return false;
            using (ready) ready.Set();
            return true;
        }
    }
}
