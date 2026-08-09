using System.IO;
using MythicTrineDuel.Data;
using UnityEditor;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Gera as texturas de placeholder do projeto por código (Fase 0 do roadmap: "placeholder
    /// primeiro"). Assim o jogo fica apresentável sem nenhum asset externo, e a Fase 6 só
    /// precisa substituir os PNGs desta pasta pela arte final.
    /// </summary>
    public static class PlaceholderArtGenerator
    {
        public const string ArtFolder = "Assets/Art/Placeholders";

        public const string FrameSprite = ArtFolder + "/frame_rounded.png";
        public const string PanelSprite = ArtFolder + "/panel_rounded.png";
        public const string CircleSprite = ArtFolder + "/circle.png";

        public static string ArtworkPath(Mythology mythology) => $"{ArtFolder}/card_art_{mythology}.png".ToLowerInvariant();

        public static void GenerateAll()
        {
            Directory.CreateDirectory(ArtFolder);

            WriteSprite(FrameSprite, BuildRoundedRect(96, 96, 22, 6), 96, 96, new Vector4(26, 26, 26, 26));
            WriteSprite(PanelSprite, BuildRoundedRect(64, 64, 16, 0), 64, 64, new Vector4(18, 18, 18, 18));
            WriteSprite(CircleSprite, BuildCircle(64), 64, 64, Vector4.zero);

            foreach (Mythology mythology in System.Enum.GetValues(typeof(Mythology)))
            {
                WriteSprite(ArtworkPath(mythology), BuildMythologyArtwork(mythology, 192, 256), 192, 256, Vector4.zero);
            }

            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ desenho

        /// <summary>Retângulo arredondado branco. Com <paramref name="outlineWidth"/> vira só a moldura, oca no meio.</summary>
        private static Color[] BuildRoundedRect(int width, int height, int radius, int outlineWidth)
        {
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float outer = RoundedRectCoverage(x, y, width, height, radius);
                    float alpha = outer;

                    if (outlineWidth > 0)
                    {
                        // Fura o miolo para sobrar apenas a borda, que é o que dá a "moldura" da carta.
                        float inner = RoundedRectCoverage(
                            x - outlineWidth, y - outlineWidth,
                            width - outlineWidth * 2, height - outlineWidth * 2,
                            Mathf.Max(1, radius - outlineWidth));
                        alpha = Mathf.Clamp01(outer - inner);
                    }

                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            return pixels;
        }

        /// <summary>Cobertura antialiasada de um pixel dentro do retângulo arredondado (0 fora, 1 dentro).</summary>
        private static float RoundedRectCoverage(float x, float y, float width, float height, float radius)
        {
            if (width <= 0 || height <= 0) return 0f;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(halfW, halfH));

            // Distância assinada até a borda do retângulo arredondado, centrado na origem.
            float px = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
            float py = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
            float dx = Mathf.Max(px, 0f);
            float dy = Mathf.Max(py, 0f);
            float distance = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

            return Mathf.Clamp01(0.5f - distance);
        }

        private static Color[] BuildCircle(int size)
        {
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float radius = center - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance));
                }
            }

            return pixels;
        }

        /// <summary>
        /// Arte de placeholder de cada mitologia: um padrão geométrico simples e distinto,
        /// só para as cartas não ficarem todas iguais antes da arte final.
        /// </summary>
        private static Color[] BuildMythologyArtwork(Mythology mythology, int width, int height)
        {
            var pixels = new Color[width * height];
            Color baseColor = MythologyColor(mythology);
            Color accent = Color.Lerp(baseColor, Color.white, 0.45f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;

                    // Gradiente vertical de fundo.
                    Color color = Color.Lerp(baseColor * 0.55f, baseColor, v);

                    float pattern;
                    switch (mythology)
                    {
                        case Mythology.Greek:
                            // Colunas verticais, lembrando um templo.
                            pattern = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5f)) > 0.86f ? 1f : 0f;
                            break;
                        case Mythology.Norse:
                            // Losangos entrelaçados.
                            pattern = Mathf.Abs(Mathf.Sin((u + v) * Mathf.PI * 6f) *
                                                Mathf.Sin((u - v) * Mathf.PI * 6f)) > 0.80f ? 1f : 0f;
                            break;
                        default:
                            // Faixas horizontais, lembrando hieróglifos empilhados.
                            pattern = Mathf.Repeat(v * 9f, 1f) < 0.28f ? 1f : 0f;
                            break;
                    }

                    color = Color.Lerp(color, accent, pattern * 0.5f);

                    // Vinheta suave nas bordas para a arte não brigar com a moldura.
                    float vignette = 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 1.3f);
                    color *= Mathf.Lerp(0.65f, 1f, vignette);
                    color.a = 1f;

                    pixels[y * width + x] = color;
                }
            }

            return pixels;
        }

        private static Color MythologyColor(Mythology mythology)
        {
            switch (mythology)
            {
                case Mythology.Norse: return new Color(0.30f, 0.45f, 0.62f);
                case Mythology.Egyptian: return new Color(0.62f, 0.48f, 0.22f);
                default: return new Color(0.52f, 0.36f, 0.30f);
            }
        }

        // ------------------------------------------------------------------ escrita

        private static void WriteSprite(string path, Color[] pixels, int width, int height, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
