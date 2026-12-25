using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Same original brand authored for the launcher, configured through the native Unity API.
    // Product/company changes use StandaloneCareerPaths; icon does not alter save paths.
    internal static class ProjectBrandIcon
    {
        private const string Path = "Assets/StreamerLife/Integration/Brand/StreamerLife.png";

        public static void Configure()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (icon == null || icon.width != 512 || icon.height != 512)
                throw new BuildFailedException("Missing the approved original 512px Streamer Life icon.");

            var target = NamedBuildTarget.Standalone;
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes.Length == 0)
                throw new BuildFailedException("Unity has no standalone application icon slots.");
            var icons = new Texture2D[sizes.Length];
            Array.Fill(icons, icon);
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
            Texture2D[] assigned = PlayerSettings.GetIcons(target, IconKind.Application);
            if (assigned.Length != icons.Length)
                throw new BuildFailedException("Unity did not assign standalone application icons.");
            foreach (var assignedIcon in assigned)
                if (assignedIcon != icon)
                    throw new BuildFailedException("Unity returned a different standalone icon.");
            Debug.Log("STL_PLAYER_ICON_READY: approved Streamer Life artwork assigned to " + sizes.Length + " standalone icon sizes.");
        }
    }
}
