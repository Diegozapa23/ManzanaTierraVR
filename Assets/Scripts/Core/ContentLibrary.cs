using TMPro;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>Materiales, texturas y fuente compartidos por toda la experiencia.</summary>
    [CreateAssetMenu(menuName = "ManzanaTierra/Content Library")]
    public class ContentLibrary : ScriptableObject
    {
        [Header("Habitación")]
        public Material roomWall;
        public Material roomFloor;
        public Material pedestal;
        public Material blobShadow;

        [Header("Manzana")]
        public Material appleSkin;
        public Material applePulp;
        public Material appleSeed;
        public Material stem;
        public Material leaf;
        public Material particle;
        public Material molecule;

        [Header("Planeta")]
        public Material crustSurface;
        public Material crustCut;
        public Material mantle;
        public Material outerCore;
        public Material innerCore;
        public Material atmosphere;

        [Header("UI 3D")]
        public Material labelBackground;
        public Material line;
        public Material button;

        [Header("Texturas")]
        public Texture2D labelBackgroundTexture;
        public Texture2D blobShadowTexture;

        [Header("Tipografía")]
        public TMP_FontAsset labelFont;
    }
}
