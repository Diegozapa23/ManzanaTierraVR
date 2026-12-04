using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ManzanaTierra.EditorTools
{
    public sealed class GeneratedMaterials
    {
        public Material roomWall;
        public Material roomFloor;
        public Material pedestal;
        public Material blobShadow;
        public Material appleSkin;
        public Material applePulp;
        public Material appleSeed;
        public Material stem;
        public Material leaf;
        public Material particle;
        public Material molecule;
        public Material crustSurface;
        public Material crustCut;
        public Material mantle;
        public Material outerCore;
        public Material innerCore;
        public Material atmosphere;
        public Material labelBackground;
        public Material line;
        public Material button;
    }

    /// <summary>Crea/actualiza los materiales URP usados por la escena.</summary>
    public static class MaterialFactory
    {
        private const string Folder = "Assets/Generated/Materials";

        public static GeneratedMaterials GenerateAll(GeneratedTextures textures)
        {
            EnsureFolder(Folder);

            var m = new GeneratedMaterials
            {
                roomWall = Lit("RoomWall", new Color(0.93f, 0.93f, 0.95f), 0.05f),
                roomFloor = Lit("RoomFloor", new Color(0.74f, 0.74f, 0.77f), 0.08f),
                pedestal = Lit("Pedestal", new Color(0.97f, 0.97f, 0.98f), 0.15f),

                appleSkin = Lit("AppleSkin", Color.white, 0.38f, textures.appleSkin),
                applePulp = Lit("ApplePulp", new Color(0.96f, 0.90f, 0.70f), 0.18f),
                appleSeed = Lit("AppleSeed", new Color(0.20f, 0.11f, 0.05f), 0.10f),
                stem = Lit("Stem", new Color(0.33f, 0.20f, 0.09f), 0.10f),
                leaf = Lit("Leaf", new Color(0.18f, 0.44f, 0.14f), 0.20f),

                particle = ShaderMat("Particle", "ManzanaTierra/ParticleCloud"),
                molecule = ShaderMat("Molecule", "ManzanaTierra/Molecule"),

                crustSurface = Lit("EarthCrust", Color.white, 0.12f, textures.earth),
                crustCut = Lit("CrustCut", new Color(0.34f, 0.21f, 0.12f), 0.05f),
                mantle = Lit("Mantle", new Color(0.72f, 0.21f, 0.06f), 0.05f, null, new Color(0.20f, 0.04f, 0.01f)),
                outerCore = Lit("OuterCore", new Color(1.00f, 0.45f, 0.08f), 0.05f, null, new Color(0.55f, 0.18f, 0.02f)),
                innerCore = Lit("InnerCore", new Color(1.00f, 0.84f, 0.38f), 0.05f, null, new Color(0.65f, 0.45f, 0.10f)),

                atmosphere = ShaderMat("Atmosphere", "ManzanaTierra/Atmosphere"),
                labelBackground = Transparent("LabelBackground", textures.labelBackground, Color.white),
                line = Transparent("Line", null, Color.white),
                blobShadow = Transparent("BlobShadow", textures.blobShadow, new Color(0f, 0f, 0f, 0.65f)),
                button = Lit("Button", new Color(0.97f, 0.97f, 0.98f), 0.30f)
            };

            if (m.molecule != null) m.molecule.SetFloat("_Shade", 0.42f);
            if (m.atmosphere != null)
            {
                m.atmosphere.SetColor("_Color", new Color(0.35f, 0.62f, 1f, 1f));
                m.atmosphere.SetFloat("_Strength", 0.55f);
                m.atmosphere.SetFloat("_Power", 2.6f);
            }
            if (m.particle != null) m.particle.enableInstancing = true;

            AssetDatabase.SaveAssets();
            return m;
        }

        private static Material Lit(string name, Color color, float smoothness,
            Texture2D map = null, Color? emission = null)
        {
            Material mat = GetOrCreate(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            if (map != null)
            {
                mat.SetTexture("_BaseMap", map);
                mat.SetTexture("_MainTex", map);
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Transparent(string name, Texture2D map, Color color)
        {
            Material mat = GetOrCreate(name, "ManzanaTierra/UnlitTransparent");
            if (map != null) mat.SetTexture("_BaseMap", map);
            mat.SetColor("_BaseColor", color);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material ShaderMat(string name, string shaderName)
        {
            Material mat = GetOrCreate(name, shaderName);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreate(string name, string shaderName)
        {
            string path = $"{Folder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[ManzanaTierra] Shader no encontrado: " + shaderName);
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (existing == null)
            {
                existing = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(existing, path);
            }
            else if (existing.shader != shader)
            {
                existing.shader = shader;
            }
            return existing;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            AssetDatabase.CreateFolder("Assets/Generated", "Materials");
        }
    }
}
