using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Espacio blanco minimalista: sin paredes visibles (el limite de movimiento lo pone
    /// PlayerLocomotion con width/depth), suelo enorme que se funde con el fondo por la niebla,
    /// pedestales y sombras suaves.
    /// Todo se genera una vez al arrancar y se combina con static batching.
    /// </summary>
    public class RoomBuilder : MonoBehaviour
    {
        public ContentLibrary content;
        public float width = 30f;
        public float height = 8f;
        public float depth = 30f;

        [Tooltip("false = espacio abierto: hay limite para caminar pero no se ven paredes.")]
        public bool showWalls = false;
        [Tooltip("Lado del suelo cuando no hay paredes; mucho mayor que el limite para no ver su borde.")]
        public float openFloorSize = 200f;

        private void Start()
        {
            if (content == null) content = AppBootstrap.Content;

            var staticRoot = new GameObject("StaticRoom");
            staticRoot.transform.SetParent(transform, false);

            if (showWalls) BuildShell(staticRoot.transform);
            BuildFloor(staticRoot.transform);
            // Pedestal bajo la manzana (donde este) y bajo el planeta solo si esta activo.
            var apple = AppleExperience.Instance;
            Vector3 applePos = apple != null && apple.appleRoot != null ? apple.appleRoot.position : new Vector3(-0.18f, 0f, 0.58f);
            applePos.y = 0f;
            var planet = PlanetExperience.Instance;
            bool showPlanet = planet != null && planet.isActiveAndEnabled;

            if (showPlanet) BuildPedestal(staticRoot.transform, new Vector3(0.40f, 0f, 0.78f), 0.24f, 0.82f);

            StaticBatchingUtility.Combine(staticRoot);

            if (showPlanet) BuildShadow(transform, new Vector3(0.40f, 0.822f, 0.78f), 0.70f);

            // Pedestal y sombra de la manzana en un grupo propio (sin static batching)
            // para poder ocultarlos con ella.
            if (apple != null)
            {
                var stand = new GameObject("SoporteManzana");
                stand.transform.SetParent(transform, false);
                // Base baja y ancha: la manzana es del alto del personaje.
                BuildPedestal(stand.transform, applePos, apple.pedestalRadius, apple.pedestalHeight);
                BuildShadow(stand.transform, applePos + new Vector3(0f, apple.pedestalHeight + 0.002f, 0f), apple.pedestalRadius * 2.0f);
                apple.stand = stand;
                stand.SetActive(apple.IsShown || apple.showOnStart);
            }
        }

        private void BuildShell(Transform parent)
        {
            var go = new GameObject("Shell");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);

            Mesh mesh = MeshUtil.CreateBox(new Vector3(width, height, depth));
            Vector3[] normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
            mesh.normals = normals;
            int[] tris = mesh.triangles;
            System.Array.Reverse(tris);
            mesh.triangles = tris;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = content.roomWall;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void BuildFloor(Transform parent)
        {
            var go = new GameObject("Floor");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = showWalls
                ? new Vector3(width, depth, 1f)
                : new Vector3(openFloorSize, openFloorSize, 1f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.CreateQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = content.roomFloor;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void BuildPedestal(Transform parent, Vector3 position, float radius, float heightMeters)
        {
            var go = new GameObject("Pedestal");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            var profile = new[]
            {
                new Vector2(radius, 0f),
                new Vector2(radius, heightMeters),
                new Vector2(radius * 0.96f, heightMeters + 0.012f)
            };
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.CreateLathe(profile, 28, true, true);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = content.pedestal;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void BuildShadow(Transform parent, Vector3 position, float size)
        {
            var go = new GameObject("BlobShadow");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size, size, 1f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.CreateQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = content.blobShadow;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
