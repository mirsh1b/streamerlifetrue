using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace StreamerLife.Launcher
{
    internal static class Wire
    {
        public const string Repo = "mirsh1b/streamerlifetrue";
        public const string Archive = "StreamerLifeTrue-Windows-x64.zip";
        public const string Manifest = "streamerlifetrue-win-x64.json";
        public const string FilesManifest = "streamerlifetrue-files-win-x64.json";
        public const string PatchManifest = "streamerlifetrue-patch-win-x64.json";
        public const string PatchArchive = "StreamerLifeTrue-Windows-x64-patch.zip";
        public const string LauncherArchive = "StreamerLifeTrue-Launcher-Windows-x64.zip";
        public const string LauncherManifest = "streamerlifetrue-launcher-win-x64.json";
        public const string LauncherExe = "StreamerLifeTrue.Launcher.exe";
        public const string Exe = "StreamerLifeTrue.exe";
        public const long MaxArchive = 4L * 1024 * 1024 * 1024;
        public static T Read<T>(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes, false))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
        public static byte[] Write<T>(T value)
        {
            using (var stream = new MemoryStream())
            { new DataContractJsonSerializer(typeof(T)).WriteObject(stream, value); return stream.ToArray(); }
        }
        public static bool Hex(string value, int length) =>
            value != null && value.Length == length && value.All(c => "0123456789abcdef".Contains(c));
        public static bool TagSafe(string tag) => !string.IsNullOrEmpty(tag) && tag.Length <= 80 &&
            Regex.IsMatch(tag, @"\A[A-Za-z0-9][A-Za-z0-9._-]*\z");
        public static Uri AssetUri(string tag, string asset, string supplied)
        {
            if (!TagSafe(tag) || (asset != Archive && asset != Manifest && asset != LauncherArchive && asset != LauncherManifest && asset != FilesManifest && asset != PatchManifest && asset != PatchArchive)) throw Bad("Некорректное имя выпуска.");
            string address = "https://github.com/" + Repo + "/releases/download/" + tag + "/" + asset;
            if (!string.Equals(supplied, address, StringComparison.Ordinal)) throw Bad("Адрес файла выпуска не совпадает с репозиторием.");
            return new Uri(address);
        }
        public static InvalidDataException Bad(string message) => new InvalidDataException(message);
    }

#pragma warning disable CS0649 // DataContractJsonSerializer populates wire fields.
    [DataContract]
    internal sealed class ReleaseManifest
    {
        [DataMember(Name="schemaVersion")] public int Schema;
        [DataMember(Name="repo")] public string Repo;
        [DataMember(Name="version")] public string Version;
        [DataMember(Name="commit")] public string Commit;
        [DataMember(Name="builtUtc")] public string BuiltUtc;
        [DataMember(Name="archive")] public string Archive;
        [DataMember(Name="sha256")] public string Sha256;
        [DataMember(Name="sizeBytes")] public long Size;
        [DataMember(Name="entryPoint")] public string EntryPoint;

        public void Validate(bool launcher = false)
        {
            if (Schema != 1 || Repo != Wire.Repo || Archive != (launcher ? Wire.LauncherArchive : Wire.Archive) || EntryPoint != (launcher ? Wire.LauncherExe : Wire.Exe) ||
                !Wire.Hex(Commit, 40) || !Wire.Hex(Sha256, 64) || Size <= 0 || Size > (launcher ? 8L * 1024 * 1024 : Wire.MaxArchive) ||
                (launcher && (!System.Version.TryParse(Version, out var actual) || actual.Build < 0 || actual.Revision >= 0)) ||
                string.IsNullOrWhiteSpace(Version) || Version.Length > 40 || Version.Any(char.IsControl) ||
                string.IsNullOrEmpty(BuiltUtc) || !BuiltUtc.EndsWith("Z", StringComparison.Ordinal) ||
                !DateTimeOffset.TryParse(BuiltUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
                throw Wire.Bad("Формат сведений о сборке не поддерживается.");
        }
    }

    [DataContract]
    internal sealed class GitRelease
    {
        [DataMember(Name="tag_name")] public string Tag;
        [DataMember(Name="draft")] public bool Draft;
        [DataMember(Name="prerelease")] public bool Prerelease;
        [DataMember(Name="published_at")] public string Published;
        [DataMember(Name="assets")] public List<GitAsset> Assets;
    }
    [DataContract]
    internal sealed class GitAsset
    {
        [DataMember(Name="name")] public string Name;
        [DataMember(Name="browser_download_url")] public string Url;
        [DataMember(Name="size")] public long Size;
        [DataMember(Name="digest")] public string Digest;
    }

    internal sealed class AvailableBuild
    {
        public ReleaseManifest Manifest;
        public Uri ArchiveUri;
        public GitRelease Release;
        public string SignalTag;
    }
    internal sealed class ReleasePair
    {
        internal string DiscoveryNotice;
        public AvailableBuild Game,Launcher;
    }
#pragma warning restore CS0649
}
