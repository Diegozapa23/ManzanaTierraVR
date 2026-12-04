using System.IO;
using UnityEditor;
using UnityEngine;

namespace ManzanaTierra.EditorTools
{
    public sealed class GeneratedTextures
    {
        public Texture2D labelBackground;
        public Texture2D blobShadow;
        public Texture2D appleSkin;
        public Texture2D earth;
    }

    /// <summary>Texturas procedurales guardadas como PNG con importación ASTC para Android.</summary>
    public static class TextureFactory
    {
        private const string Folder = "Assets/Generated/Textures";

        public static GeneratedTextures GenerateAll()
        {
            EnsureFolder(Folder);
            var t = new GeneratedTextures
            {
                labelBackground = MakeLabelBackground(),
                blobShadow = MakeBlobShadow(),
                appleSkin = MakeAppleSkin(),
                earth = MakeEarth()
            };

            Save(t.labelBackground, "LabelBackground", true, false, 256, 256, TextureImporterFormat.ASTC_4x4, TextureWrapMode.Clamp);
            Save(t.blobShadow, "BlobShadow", true, false, 128, 128, TextureImporterFormat.ASTC_4x4, TextureWrapMode.Clamp);
            Save(t.appleSkin, "AppleSkin", false, true, 512, 512, TextureImporterFormat.ASTC_6x6, TextureWrapMode.Repeat);
            Save(t.earth, "Earth", false, true, 1024, 1024, TextureImporterFormat.ASTC_6x6, TextureWrapMode.Repeat);

            AssetDatabase.Refresh();
            t.labelBackground = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/LabelBackground.png");
            t.blobShadow = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/BlobShadow.png");
            t.appleSkin = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/AppleSkin.png");
            t.earth = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Earth.png");
            return t;
        }

        // ------------------------------------------------------------- formas
        private static Texture2D MakeLabelBackground()
        {
            const int w = 256, h = 128;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float ny = (y + 0.5f) / h * 2f - 1f;
                    float d = RoundedBox(nx, ny, 0.95f, 0.88f, 0.28f);
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, -0.015f, d));
                    float border = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.09f, -0.02f, d));
                    Color c = Color.Lerp(new Color(0.82f, 0.82f, 0.84f), Color.white, border);
                    c.a = alpha * 0.96f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBlobShadow()
        {
            const int s = 128;
            var tex = NewTexture(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s * 2f - 1f;
                    float ny = (y + 0.5f) / s * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f) * 0.6f;
                    px[y * s + x] = new Color(0f, 0f, 0f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeAppleSkin()
        {
            const int w = 512, h = 256;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            Color red = new Color(0.74f, 0.07f, 0.06f);
            Color yellow = new Color(0.93f, 0.62f, 0.12f);
            Color dark = new Color(0.48f, 0.03f, 0.04f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float stripes = Mathf.PerlinNoise(u * 22f, v * 4f) * 0.65f +
                                    Mathf.PerlinNoise(u * 51f + 4f, v * 9f) * 0.35f;
                    Color c = Color.Lerp(red, yellow, Mathf.Pow(stripes, 2.2f) * 0.55f);
                    c = Color.Lerp(c, dark, Mathf.Clamp01(1f - v) * 0.22f);

                    float speck = Hash(x, y);
                    if (speck > 0.988f) c = Color.Lerp(c, new Color(1f, 0.85f, 0.55f), 0.6f);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeEarth()
        {
            const int w = 1024, h = 512;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            Color deep = new Color(0.015f, 0.07f, 0.20f);
            Color shallow = new Color(0.04f, 0.26f, 0.46f);
            Color landLow = new Color(0.16f, 0.36f, 0.15f);
            Color landHigh = new Color(0.52f, 0.46f, 0.27f);
            Color mountain = new Color(0.42f, 0.40f, 0.36f);
            Color ice = new Color(0.92f, 0.95f, 0.97f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float lat = (0.5f - v) * Mathf.PI;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float n = Fbm(u * 5f + 2.3f, v * 2.6f + 7.1f, 4);
                    float detail = Fbm(u * 13f + 9.7f, v * 7f + 3.1f, 3);

                    // Oceano alrededor del ancla de la etiqueta "Océanos".
                    float du = Mathf.Abs(u - 0.194f);
                    du = Mathf.Min(du, 1f - du);
                    float dv = v - 0.583f;
                    float nearLabel = Mathf.Sqrt(du * du + dv * dv);
                    bool forceOcean = nearLabel < 0.15f;

                    float seaLevel = 0.54f;
                    bool isLand = n + detail * 0.16f > seaLevel && !forceOcean;

                    Color c;
                    if (isLand)
                    {
                        float height = Mathf.InverseLerp(seaLevel, 0.85f, n + detail * 0.16f);
                        c = Color.Lerp(landLow, landHigh, Mathf.SmoothStep(0f, 1f, height));
                        if (height > 0.72f) c = Color.Lerp(c, mountain, Mathf.InverseLerp(0.72f, 1f, height));
                    }
                    else
                    {
                        float depth = Mathf.Clamp01((seaLevel - n) * 2.2f + detail * 0.2f);
                        c = Color.Lerp(shallow, deep, depth);
                    }

                    float polar = Mathf.InverseLerp(1.02f, 1.38f, Mathf.Abs(lat));
                    if (polar > 0f)
                        c = Color.Lerp(c, ice, Mathf.Clamp01(polar + (detail - 0.5f) * 0.3f));

                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------ guardado
        private static Texture2D NewTexture(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = "Generated",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static void Save(Texture2D tex, string name, bool alpha, bool mipmaps,
            int maxSize, int androidMaxSize, TextureImporterFormat androidFormat, TextureWrapMode wrap)
        {
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = alpha;
            imp.mipmapEnabled = mipmaps;
            imp.wrapMode = wrap;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = maxSize;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.sRGBTexture = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = false;

            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = androidMaxSize;
            android.format = androidFormat;
            android.compressionQuality = 100;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        // -------------------------------------------------------------- utils
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static float RoundedBox(float x, float y, float bx, float by, float r)
        {
            float qx = Mathf.Abs(x) - bx + r;
            float qy = Mathf.Abs(y) - by + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return Mathf.Min(Mathf.Max(qx, qy), 0f) + outside - r;
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return (n ^ (n >> 16)) / 4294967295f;
            }
        }

        private static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.55f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, y * freq) * amp;
                freq *= 2.03f;
                amp *= 0.5f;
            }
            return sum;
        }
    }
}
