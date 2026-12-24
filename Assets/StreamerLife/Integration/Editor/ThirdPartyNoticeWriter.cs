using System.IO;
using System.Text;
using UnityEditor.Build;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal static class ThirdPartyNoticeWriter
    {
        private static readonly string[] RequiredNotices =
        {
            "Assets/StreamerLife/Environment/ART-SOURCES.md",
            "Assets/StreamerLife/Environment/StarterDorm/ART-SOURCES.md",
            "Assets/StreamerLife/Environment/Resources/ApartmentArt/ArtCredits.txt",
            "Assets/StreamerLife/Workstation/SOURCE_MODELS.json",
            "Assets/StreamerLife/Audio/SOURCES.json",
            "Assets/StreamerLife/Computer/FONT-LICENSE.txt",
            "Assets/StreamerLife/Computer/ARENA-ASSETS.json"
        };

        public static void Validate()
        {
            foreach (var path in RequiredNotices)
            {
                var full = Resolve(path);
                if (!File.Exists(full) || new FileInfo(full).Length == 0)
                    throw new BuildFailedException("Missing required asset attribution: " + path);
            }
        }

        private static string Resolve(string projectRelativePath) =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, projectRelativePath);

        public static void Write(string playerDirectory)
        {
            Validate();
            var text = new StringBuilder("Streamer Life True • Third-party assets and notices\n");
            text.AppendLine("Source project: https://github.com/mirsh1b/streamerlifetrue");
            text.AppendLine("The game contains original and adapted assets; see their credit and license details below.");
            foreach (var path in RequiredNotices)
            {
                text.AppendLine();
                text.AppendLine("====== " + path + " ======");
                text.AppendLine(File.ReadAllText(Resolve(path), Encoding.UTF8));
            }

            File.WriteAllText(Path.Combine(playerDirectory, "ThirdPartyNotices.txt"),
                text.ToString(), new UTF8Encoding(false));
        }
    }
}
