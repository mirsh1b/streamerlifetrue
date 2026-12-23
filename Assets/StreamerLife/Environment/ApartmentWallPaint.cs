using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // One instance per room. No material cloning, no modified shared assets and no shader variants.
    internal sealed class ApartmentWallPaint
    {
        [Serializable] private sealed class Palette { public Entry[] choices = Array.Empty<Entry>(); }
        [Serializable] private sealed class Entry { public string id = ""; public string label = ""; public string tint = ""; }
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly Renderer[] walls;
        private readonly MaterialPropertyBlock[] original;
        private readonly MaterialPropertyBlock change = new MaterialPropertyBlock();
        private readonly Color[] tints;
        internal int Index { get; private set; }
        internal float DiffuseReturn => Index==0 ? 1f : Mathf.Clamp(tints[Index].linear.grayscale/.94f,.08f,1.18f);

        internal ApartmentWallPaint(Transform root)
        {
            var asset = Resources.Load<TextAsset>("ApartmentArt/WallPaintPalette");
            if (!asset) throw new InvalidOperationException("Не найдена палитра стен квартиры.");
            var palette = JsonUtility.FromJson<Palette>(asset.text);
            if (palette?.choices == null || palette.choices.Length != 6 || palette.choices[0].id != "original")
                throw new InvalidOperationException("Некорректная палитра стен квартиры.");
            tints = new Color[palette.choices.Length];
            for (int i = 1; i < tints.Length; ++i)
                if (!ColorUtility.TryParseHtmlString(palette.choices[i].tint,out tints[i]))
                    throw new InvalidOperationException("Некорректный оттенок стен: " + palette.choices[i].id);

            walls = new[] { root.Find("Shell/Plaster")?.GetComponent<Renderer>(), root.Find("Shell/Accent")?.GetComponent<Renderer>() };
            original = new MaterialPropertyBlock[walls.Length];
            for (int i = 0; i < walls.Length; ++i)
            {
                if (!walls[i] || !walls[i].sharedMaterial || !walls[i].sharedMaterial.HasProperty(BaseColor))
                    throw new InvalidOperationException("Не найден материал покраски стен.");
                original[i] = new MaterialPropertyBlock();
                walls[i].GetPropertyBlock(original[i]);
            }
        }

        internal void Apply(int next)
        {
            next = Mathf.Clamp(next, 0, tints.Length - 1);
            if (Index == next) return;
            for (int i = 0; i < walls.Length; ++i)
            {
                if (next == 0) walls[i].SetPropertyBlock(original[i].isEmpty ? null : original[i]);
                else
                {
                    walls[i].GetPropertyBlock(change);
                    // SetColor accepts sRGB; Unity converts in its Linear HDRP player. No double gamma conversion.
                    change.SetColor(BaseColor, tints[next]);
                    walls[i].SetPropertyBlock(change);
                }
            }
            Index = next;
        }
    }
}
