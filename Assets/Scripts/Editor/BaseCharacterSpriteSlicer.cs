using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace AdventuresOfInertia.Editor
{
    /// <summary>
    /// Slices BaseCharacter sheets using alpha-projection bounding boxes,
    /// bottom-flush foot alignment (0 px bottom padding), and head-centered X pivots.
    /// </summary>
    public static class BaseCharacterSpriteSlicer
    {
        private const string IdleRunPath = "Assets/Art/Sprites/BaseCharacter/BaseCharacter_Idle_Run_Sheet-background-removed.png";
        private const string MovementExtraPath = "Assets/Art/Sprites/BaseCharacter/BaseCharacter_jump_dash_Dodge_wall_bounce_background_removed.png";
        private const string GroundComboPath = "Assets/Art/Sprites/BaseCharacter/Base_Character_Attack_combo_background_removed.png";
        private const string AirComboPath = "Assets/Art/Sprites/BaseCharacter/BaseCharacters_AirAttacks_background_removed.png";

        private const byte AlphaThreshold = 15;
        private const byte BottomAlphaThreshold = 100;
        private const int PaddingPx = 2;
        private const int MinBandHeight = 18;
        private const int MinSpriteWidth = 15;

        [MenuItem("Inertia/Art/Slice All Character Sheets")]
        public static void SliceAllSheets()
        {
            SliceSheet();
            SliceMovementExtraSheet();
            SliceGroundComboSheet();
            SliceAirComboSheet();
        }

        [MenuItem("Inertia/Art/Slice Base Character Sheet")]
        public static void SliceSheet()
        {
            var rowNames = new[] { "Idle_Unarmed", "Run_Unarmed", "Idle_Weapon", "Run_Weapon" };
            SliceTexture(IdleRunPath, 4, (r, c) => $"{rowNames[r]}_{c}");
        }

        [MenuItem("Inertia/Art/Slice Movement Extra Sheet")]
        public static void SliceMovementExtraSheet()
        {
            SliceTexture(MovementExtraPath, 4, (r, c) => r switch
            {
                0 => $"Jump_Weapon_{c}",
                1 => c < 3 ? $"Land_Weapon_{c}" : $"WallBounce_Weapon_{c - 3}",
                2 => $"Dash_Slide_Weapon_{c}",
                3 => $"Dodge_Backflip_Weapon_{c}",
                _ => $"Extra_{r}_{c}"
            });
        }

        [MenuItem("Inertia/Art/Slice Ground Combo Sheet")]
        public static void SliceGroundComboSheet()
        {
            var rowNames = new[] { "Combo1_Slash", "Combo2_Slash", "Combo3_Smash" };
            SliceTexture(GroundComboPath, 3, (r, c) => $"{rowNames[r]}_{c}");
        }

        [MenuItem("Inertia/Art/Slice Air Combo Sheet")]
        public static void SliceAirComboSheet()
        {
            var rowNames = new[] { "AirSlash1", "AirSlash2" };
            SliceTexture(AirComboPath, 2, (r, c) => $"{rowNames[r]}_{c}");
        }

        private static void SliceTexture(string sheetPath, int expectedRows, Func<int, int, string> nameResolver)
        {
            var importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"TextureImporter not found at: {sheetPath}");
                return;
            }

            bool prevReadable = importer.isReadable;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.isReadable = true;
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            Color32[] pixels = texture.GetPixels32();
            int w = texture.width;
            int h = texture.height;

            var rowBands = FindRowBandsTopDown(pixels, w, h);
            if (rowBands.Count != expectedRows)
                Debug.LogWarning($"Expected {expectedRows} sprite rows on {sheetPath}, found {rowBands.Count}.");

            var rects = new List<SpriteRect>(32);

            for (int r = 0; r < rowBands.Count && r < expectedRows; r++)
            {
                var (topY, bottomY) = rowBands[r];
                var colSpans = FindColumnSpans(pixels, w, h, topY, bottomY);

                for (int c = 0; c < colSpans.Count; c++)
                {
                    var (minX, maxX) = colSpans[c];
                    int x0 = Mathf.Max(0, minX - PaddingPx);
                    int x1 = Mathf.Min(w - 1, maxX + PaddingPx);
                    int yTop = Mathf.Max(0, topY - PaddingPx);
                    int yBot = FindTightBottomY(pixels, w, h, minX, maxX, topY, bottomY);

                    int rectW = x1 - x0 + 1;
                    int rectH = yBot - yTop + 1;
                    int unityY = h - 1 - yBot;

                    float headCenterX = FindHeadCenterX(pixels, w, h, minX, maxX, topY, bottomY);
                    float pivotX = Mathf.Clamp01((headCenterX - x0) / rectW);

                    rects.Add(new SpriteRect
                    {
                        name = nameResolver(r, c),
                        spriteID = GUID.Generate(),
                        rect = new Rect(x0, unityY, rectW, rectH),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(pivotX, 0f)
                    });
                }
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();

            importer.isReadable = prevReadable;
            importer.SaveAndReimport();
            Debug.Log($"Sliced {rects.Count} alpha-bounded sprites on {sheetPath}.");
        }

        private static List<(int topY, int bottomY)> FindRowBandsTopDown(Color32[] pixels, int w, int h)
        {
            var bands = new List<(int, int)>();
            bool inBand = false;
            int start = 0;

            for (int yTop = 0; yTop < h; yTop++)
            {
                int rowOffset = (h - 1 - yTop) * w;
                bool hasPixel = false;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[rowOffset + x].a > AlphaThreshold)
                    {
                        hasPixel = true;
                        break;
                    }
                }

                if (hasPixel && !inBand)
                {
                    inBand = true;
                    start = yTop;
                }
                else if (!hasPixel && inBand)
                {
                    inBand = false;
                    if (yTop - start >= MinBandHeight)
                        bands.Add((start, yTop - 1));
                }
            }

            if (inBand && h - start >= MinBandHeight)
                bands.Add((start, h - 1));

            return bands;
        }

        private static List<(int minX, int maxX)> FindColumnSpans(Color32[] pixels, int w, int h, int topY, int bottomY)
        {
            var spans = new List<(int, int)>();
            bool inSpan = false;
            int start = 0;

            for (int x = 0; x < w; x++)
            {
                bool hasPixel = false;
                for (int yTop = topY; yTop <= bottomY; yTop++)
                {
                    if (pixels[(h - 1 - yTop) * w + x].a > AlphaThreshold)
                    {
                        hasPixel = true;
                        break;
                    }
                }

                if (hasPixel && !inSpan)
                {
                    inSpan = true;
                    start = x;
                }
                else if (!hasPixel && inSpan)
                {
                    inSpan = false;
                    if (x - start >= MinSpriteWidth)
                        spans.Add((start, x - 1));
                }
            }

            if (inSpan && w - start >= MinSpriteWidth)
                spans.Add((start, w - 1));

            return spans;
        }

        private static float FindHeadCenterX(Color32[] pixels, int w, int h, int minX, int maxX, int bandTop, int bandBottom)
        {
            int headBottom = bandTop + Mathf.Max(1, Mathf.RoundToInt((bandBottom - bandTop) * 0.38f));
            int headMinX = maxX;
            int headMaxX = minX;

            for (int yTop = bandTop; yTop <= headBottom; yTop++)
            {
                int rowOffset = (h - 1 - yTop) * w;
                for (int x = minX; x <= maxX; x++)
                {
                    if (pixels[rowOffset + x].a > AlphaThreshold)
                    {
                        if (x < headMinX) headMinX = x;
                        if (x > headMaxX) headMaxX = x;
                    }
                }
            }

            return headMinX <= headMaxX ? (headMinX + headMaxX) * 0.5f : (minX + maxX) * 0.5f;
        }

        private static int FindTightBottomY(Color32[] pixels, int w, int h, int minX, int maxX, int bandTop, int bandBottom)
        {
            for (int yTop = bandBottom; yTop >= bandTop; yTop--)
            {
                int rowOffset = (h - 1 - yTop) * w;
                for (int x = minX; x <= maxX; x++)
                {
                    if (pixels[rowOffset + x].a > BottomAlphaThreshold)
                        return yTop;
                }
            }

            return bandBottom;
        }
    }
}
