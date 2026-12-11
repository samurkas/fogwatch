using System.Collections.Generic;
using UnityEngine;

namespace Fener
{
    /// Central place to load models, materials, sounds and fonts from Resources.
    public static class GameAssets
    {
        static readonly Dictionary<string, GameObject> models = new();
        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, AudioClip> clips = new();
        static Font font, fontBold;

        public static GameObject Model(string path)
        {
            if (!models.TryGetValue(path, out var go))
            {
                go = Resources.Load<GameObject>(path);
                if (go == null) Debug.LogWarning($"[Fener] Model not found: {path}");
                models[path] = go;
            }
            return go;
        }

        public static GameObject Spawn(string path, Transform parent, Vector3 localPos, float yRot = 0f, float scale = 1f)
        {
            var prefab = Model(path);
            GameObject go = prefab != null ? Object.Instantiate(prefab, parent) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (prefab == null) { go.transform.SetParent(parent); Object.Destroy(go.GetComponent<Collider>()); }
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yRot, 0);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// Spawns a model scaled so its footprint (or height) matches `size`, sitting on `localPos`.
        /// Kenney kits use different scales, so we measure instead of guessing.
        public static GameObject SpawnFit(string path, Transform parent, Vector3 localPos, float yRot, float size, bool byHeight = false)
        {
            var go = Spawn(path, parent, Vector3.zero, yRot, 1f);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { go.transform.localPosition = localPos; return go; }
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float measure = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float k = measure > 1e-4f ? size / measure : 1f;
            // parent may be scaled; work in parent space
            float ps = parent ? parent.lossyScale.x : 1f;
            go.transform.localScale = Vector3.one * k;
            float bottom = (b.min.y - go.transform.position.y) * k / ps;
            go.transform.localPosition = localPos - new Vector3(0, bottom, 0);
            return go;
        }

        /// Prefers a pre-made material asset in Resources/Materials (survives build shader stripping),
        /// falls back to creating one at runtime.
        public static Material Mat(string key, Color color, bool unlit = false, bool transparent = false, float emission = 0f)
        {
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = Resources.Load<Material>("Materials/" + key);
            if (m == null)
            {
                var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
                m = new Material(shader) { name = key };
                m.SetColor("_BaseColor", color);
                if (!unlit) m.SetFloat("_Smoothness", 0.15f);
                if (transparent)
                {
                    m.SetFloat("_Surface", 1);
                    m.SetFloat("_Blend", 0);
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                if (emission > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", color * emission);
                }
            }
            mats[key] = m;
            return m;
        }

        /// Creates every runtime material once, so the editor can save them as assets for builds.
        public static Dictionary<string, Material> WarmAll()
        {
            mats.Clear();   // entries from an ended Play Mode session are destroyed objects
            Mat("Cloud", new Color(0.86f, 0.89f, 0.95f));
            for (int i = 0; i < Chapter.All.Length; i++) Mat("DeepSea" + i, Chapter.All[i].sea, unlit: true);
            Mat("SeaWave", Chapter.All[0].sea);
            Mat("Shallow", Color.white, unlit: true, transparent: true);
            Mat("Foam", Color.white, unlit: true, transparent: true);
            Mat("BeamLit", new Color(1f, 0.86f, 0.4f, 0.45f), unlit: true, transparent: true);
            Mat("BeamDim", new Color(0.65f, 0.85f, 1f, 0.28f), unlit: true, transparent: true);
            Mat("Bulb", new Color(1f, 0.9f, 0.6f), emission: 3f);
            Mat("Intent", new Color(1f, 0.25f, 0.2f, 0.9f), unlit: true, transparent: true);
            Mat("Smoke", new Color(0.7f, 0.65f, 0.85f, 0.75f), unlit: true, transparent: true);
            foreach (CardType c in System.Enum.GetValues(typeof(CardType)))
            {
                var t = Cards.Tint(c);
                Mat("HL" + ColorUtility.ToHtmlStringRGB(t), new Color(t.r, t.g, t.b, 0.5f), unlit: true, transparent: true);
            }
            ParticleMat();
            return mats;
        }

        public static Material ParticleMat()
        {
            if (mats.TryGetValue("Particle", out var m) && m != null) return m;
            m = Resources.Load<Material>("Materials/Particle");
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Particle" };
                m.SetFloat("_Surface", 1);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
            }
            return mats["Particle"] = m;
        }

        public static AudioClip Clip(string path)
        {
            if (!clips.TryGetValue(path, out var c))
            {
                c = Resources.Load<AudioClip>(path);
                clips[path] = c;
            }
            return c;
        }

        public static Font Font => font ??= Resources.Load<Font>("Fonts/MPLUSRounded1c-Medium");
        public static Font FontBold => fontBold ??= Resources.Load<Font>("Fonts/MPLUSRounded1c-ExtraBold");

        /// A primitive without a collider, with a given material.
        public static GameObject Prim(PrimitiveType t, Transform parent, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = m;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
