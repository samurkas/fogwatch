using UnityEngine;

namespace Fener
{
    /// The open sea around the island: a gently waving, light-catching surface,
    /// a turquoise shallow band hugging the island and a pulsing ring of shore foam.
    public class Sea : MonoBehaviour
    {
        Mesh mesh; Vector3[] baseVerts, verts;
        Transform foam; float islandR;
        public Renderer deep, shallow;

        static Texture2D radialTex, ringTex;

        public static Sea Build(Transform board, float islandRadius, Color seaColor, int chapter)
        {
            var go = new GameObject("Sea");
            go.transform.SetParent(board, false);
            var s = go.AddComponent<Sea>();
            s.Init(islandRadius, seaColor, chapter);
            return s;
        }

        void Init(float r, Color seaColor, int chapter)
        {
            islandR = r;
            // ---- deep water: a grid mesh, displaced every frame ----
            int n = 56; float size = r * 9f;
            mesh = new Mesh { name = "SeaMesh" };
            baseVerts = new Vector3[(n + 1) * (n + 1)];
            var uv = new Vector2[baseVerts.Length];
            for (int z = 0; z <= n; z++)
                for (int x = 0; x <= n; x++)
                {
                    int i = z * (n + 1) + x;
                    baseVerts[i] = new Vector3((x / (float)n - 0.5f) * size, -0.07f, (z / (float)n - 0.5f) * size);
                    uv[i] = new Vector2(x / (float)n, z / (float)n);
                }
            var tris = new int[n * n * 6];
            for (int z = 0, t = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * (n + 1) + x;
                    tris[t++] = i; tris[t++] = i + n + 1; tris[t++] = i + 1;
                    tris[t++] = i + 1; tris[t++] = i + n + 1; tris[t++] = i + n + 2;
                }
            verts = (Vector3[])baseVerts.Clone();
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.MarkDynamic();
            var deepGo = new GameObject("Deep", typeof(MeshFilter), typeof(MeshRenderer));
            deepGo.transform.SetParent(transform, false);
            deepGo.GetComponent<MeshFilter>().sharedMesh = mesh;
            deep = deepGo.GetComponent<MeshRenderer>();
            var dm = new Material(GameAssets.Mat("SeaWave", seaColor));
            dm.SetColor("_BaseColor", Color.Lerp(seaColor, new Color(0.02f, 0.12f, 0.32f), 0.65f));
            dm.SetFloat("_Smoothness", 0.82f);
            deep.sharedMaterial = dm;
            deep.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // ---- shallow band: turquoise fading outward ----
            var sh = GameAssets.Prim(PrimitiveType.Quad, transform, null);
            sh.name = "Shallow";
            sh.transform.localRotation = Quaternion.Euler(90, 0, 0);
            sh.transform.localPosition = Vector3.up * -0.03f;
            sh.transform.localScale = Vector3.one * r * 3.4f;
            var smat = new Material(GameAssets.Mat("Shallow", Color.white, unlit: true, transparent: true));
            smat.SetTexture("_BaseMap", RadialTex());
            smat.SetColor("_BaseColor", new Color(0.3f, 0.92f, 0.9f, 0.9f));
            shallow = sh.GetComponent<Renderer>(); shallow.sharedMaterial = smat;
            shallow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // ---- shore foam: a white ring right at the island's edge ----
            var fo = GameAssets.Prim(PrimitiveType.Quad, transform, null);
            fo.name = "Foam";
            fo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            fo.transform.localPosition = Vector3.up * -0.01f;
            var fmat = new Material(GameAssets.Mat("Foam", Color.white, unlit: true, transparent: true));
            fmat.SetTexture("_BaseMap", RingTex());
            fmat.SetColor("_BaseColor", new Color(1, 1, 1, 0.6f));
            var fr = fo.GetComponent<Renderer>(); fr.sharedMaterial = fmat;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foam = fo.transform;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < verts.Length; i++)
            {
                var b = baseVerts[i];
                float d = Mathf.Sqrt(b.x * b.x + b.z * b.z);
                // waves calm down near the island so the surface never pokes through the tiles
                float amp = Mathf.Clamp01((d - islandR * 0.9f) / (islandR * 1.2f)) * 0.16f;
                verts[i].y = b.y + amp * (Mathf.Sin(b.x * 0.9f + t * 1.1f) * 0.6f + Mathf.Sin(b.z * 1.3f - t * 0.8f) * 0.4f + Mathf.Sin((b.x + b.z) * 2.1f + t * 1.7f) * 0.2f);
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();

            float pulse = 1f + Mathf.Sin(t * 1.3f) * 0.025f;
            foam.localScale = Vector3.one * islandR * 2.06f * pulse;
        }

        // white center fading to clear at the edge
        static Texture2D RadialTex()
        {
            if (radialTex) return radialTex;
            int s = 128; radialTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, d));
                    radialTex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            radialTex.Apply();
            return radialTex;
        }

        // a soft, slightly broken white ring
        static Texture2D RingTex()
        {
            if (ringTex) return ringTex;
            int s = 256; ringTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var v = new Vector2(x - s / 2f, y - s / 2f);
                    float d = v.magnitude / (s / 2f);
                    float ang = Mathf.Atan2(v.y, v.x);
                    float band = 1f - Mathf.Abs(d - 0.9f) / 0.04f;
                    float broken = 0.65f + 0.35f * Mathf.Sin(ang * 23f) * Mathf.Sin(ang * 7f + 1.3f);
                    ringTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(band) * broken));
                }
            ringTex.Apply();
            return ringTex;
        }
    }
}
