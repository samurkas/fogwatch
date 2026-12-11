using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fener
{
    public enum Ground { Water, Land }
    public enum Structure { None, Port, Lighthouse, Ruin, RuinLit }
    public enum Secret { None, Treasure, Wreck, Ambush }

    public class Tile
    {
        public Hex hex;
        public Ground ground;
        public string landModel;
        public Structure structure;
        public Secret secret;
        public bool revealed;
        public int buoy;            // turns left on a buoy (0 = none)
        public GameObject buoyGo;
        public bool lit;
        public GameObject root, fog, structureGo, secretGo, highlight;
        public bool IsWater => ground == Ground.Water;
    }

    /// Owns the map: generation, visuals, fog, light.
    public class Board : MonoBehaviour
    {
        public readonly Dictionary<Hex, Tile> tiles = new();
        public HexLayout layout;
        public Hex port;
        public int radius;
        public List<Hex> ruins = new();
        public List<Hex> pirateSpawns = new();
        System.Random rng;

        string[] LandModels;
        public LevelDef def;

        public Tile Get(Hex h) => tiles.TryGetValue(h, out var t) ? t : null;
        public Vector3 Pos(Hex h) => transform.position + layout.ToWorld(h);

        // ---------------- generation ----------------

        public void Build(LevelDef def)
        {
            this.def = def;
            LandModels = def.chapter.land;
            rng = new System.Random(def.seed);
            radius = def.radius;
            layout = MeasureLayout();

            port = new Hex(0, 0);
            foreach (var h in Hex.Range(new Hex(0, 0), radius))
            {
                var t = new Tile { hex = h, ground = Ground.Water };
                tiles[h] = t;
            }

            // Islands: random blobs.
            int blobs = 3 + radius;
            for (int i = 0; i < blobs; i++)
            {
                var c = RandomCell(1);
                int size = rng.Next(2, 5);
                var cur = c;
                for (int k = 0; k < size; k++)
                {
                    if (tiles.ContainsKey(cur)) tiles[cur].ground = Ground.Land;
                    cur = cur + Hex.Dirs[rng.Next(6)];
                }
            }

            // Port island in the middle, with water around it so ships can reach.
            tiles[port].ground = Ground.Land;
            tiles[port].structure = Structure.Port;

            // Ruins (the goals) far from the port.
            bool ruinsNear = def.number <= 2;
            var far = tiles.Keys.Where(h => h.Length >= radius - (ruinsNear ? 1 : 0) && h.Length <= radius).OrderBy(_ => rng.Next()).ToList();
            foreach (var h in far)
            {
                if (ruins.Count >= def.ruins) break;
                if (ruins.Any(r => Hex.Distance(r, h) < 3)) continue;
                ruins.Add(h);
                tiles[h].ground = Ground.Land;
                tiles[h].structure = Structure.Ruin;
            }

            // Pirate spawn points on the rim, away from ruins, with guaranteed sea lanes to the port.
            var rim = tiles.Keys.Where(h => h.Length == radius && !ruins.Contains(h)).OrderBy(_ => rng.Next()).ToList();
            foreach (var h in rim)
            {
                if (pirateSpawns.Count >= def.pirates + 3) break;
                if (pirateSpawns.Any(p => Hex.Distance(p, h) < 2)) continue;
                pirateSpawns.Add(h);
            }
            foreach (var s in pirateSpawns) CarveLane(s);

            // Secrets.
            foreach (var t in tiles.Values)
            {
                if (t.structure != Structure.None || t.hex.Length <= 1 || pirateSpawns.Contains(t.hex)) continue;
                double roll = rng.NextDouble();
                if (t.ground == Ground.Land && roll < 0.22) t.secret = Secret.Treasure;
                else if (t.IsWater && roll < 0.07) t.secret = Secret.Wreck;
                else if (t.IsWater && roll < 0.07 + def.ambushChance) t.secret = Secret.Ambush;
            }

            foreach (var t in tiles.Values)
                if (t.ground == Ground.Land) t.landModel = t.structure == Structure.Ruin ? "grass" : LandModels[rng.Next(LandModels.Length)];

            BuildVisuals();
            Reveal(port, 1, instant: true);
        }

        Hex RandomCell(int minDist)
        {
            var list = tiles.Keys.Where(h => h.Length >= minDist).ToList();
            return list[rng.Next(list.Count)];
        }

        /// Walk from the spawn toward the port turning cells into water, so every pirate has a path.
        void CarveLane(Hex from)
        {
            var cur = from;
            int guard = 0;
            while (Hex.Distance(cur, port) > 1 && guard++ < 50)
            {
                var t = tiles[cur];
                if (t.structure == Structure.None) t.ground = Ground.Water;
                var options = cur.Neighbors().Where(n => tiles.ContainsKey(n) && Hex.Distance(n, port) < Hex.Distance(cur, port)).ToList();
                cur = options[rng.Next(options.Count)];
            }
            if (tiles[cur].structure == Structure.None) tiles[cur].ground = Ground.Water;
        }

        public static float LandTop = 0.2f, WaterTop = 0.1f, HexW = 1f;
        static HexLayout cachedLayout;
        static HexLayout MeasureLayout()
        {
            if (cachedLayout != null) return cachedLayout;
            var prefab = GameAssets.Model("Hexagon/water");
            float size = 0.577f; bool pointy = true;
            if (prefab)
            {
                var tmp = Instantiate(prefab);
                var b = new Bounds(tmp.transform.position, Vector3.zero);
                foreach (var r in tmp.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                DestroyImmediate(tmp);
                pointy = b.size.z > b.size.x;
                // pointy: width = sqrt3*size ; flat: depth = sqrt3*size
                size = (pointy ? b.size.x : b.size.z) / Mathf.Sqrt(3f);
                WaterTop = b.max.y;
                HexW = Mathf.Min(b.size.x, b.size.z);
                var land = GameAssets.Model("Hexagon/grass");
                if (land)
                {
                    var lt = Instantiate(land);
                    var lb = new Bounds(lt.transform.position, Vector3.zero);
                    foreach (var r in lt.GetComponentsInChildren<Renderer>()) lb.Encapsulate(r.bounds);
                    LandTop = lb.max.y;
                    DestroyImmediate(lt);
                }
            }
            return cachedLayout = new HexLayout(size, pointy);
        }

        // ---------------- visuals ----------------

        public Renderer seaRenderer, shallowRenderer;

        void BuildVisuals()
        {
            var cloudMat = GameAssets.Mat("Cloud", new Color(0.86f, 0.89f, 0.95f));
            foreach (var t in tiles.Values)
            {
                t.root = new GameObject($"Tile {t.hex}");
                t.root.transform.SetParent(transform, false);
                t.root.transform.localPosition = layout.ToWorld(t.hex);

                string model = t.IsWater ? (t.secret == Secret.None && rng.NextDouble() < 0.12 ? "water-rocks" : "water") : t.landModel;
                if (t.structure == Structure.Port) model = "grass";
                GameAssets.Spawn("Hexagon/" + model, t.root.transform, Vector3.zero, rng.Next(6) * 60f);

                if (t.structure == Structure.Port)
                    t.structureGo = GameAssets.SpawnFit("Hexagon/building-port", t.root.transform, Vector3.up * LandTop, 180f, HexW * 0.8f);
                if (t.structure == Structure.Ruin)
                    SetRuinVisual(t, false);

                // Fog: a few puffy clouds per cell.
                t.fog = new GameObject("Fog");
                t.fog.transform.SetParent(t.root.transform, false);
                int n = 3;
                for (int i = 0; i < n; i++)
                {
                    var c = GameAssets.Prim(PrimitiveType.Sphere, t.fog.transform, cloudMat);
                    float a = i * Mathf.PI * 2f / n + (float)rng.NextDouble();
                    c.transform.localPosition = new Vector3(Mathf.Cos(a) * layout.size * 0.45f, 0.38f + (float)rng.NextDouble() * 0.12f, Mathf.Sin(a) * layout.size * 0.45f);
                    float s = layout.size * (0.95f + (float)rng.NextDouble() * 0.3f);
                    c.transform.localScale = new Vector3(s, s * 0.65f, s);
                    // no shadows: 300+ cloud puffs in big levels would double the shadow pass on phones
                }
                t.fog.AddComponent<Bob>();
            }

            // Endless sea below the board.
            float islandR = layout.size * Mathf.Sqrt(3f) * (def.radius + 0.5f);
            var sea = Sea.Build(transform, islandR, def.chapter.sea, def.chapterIndex);
            seaRenderer = sea.deep; shallowRenderer = sea.shallow;

            Ambient.Attach(transform, layout.size * Mathf.Sqrt(3f) * (def.radius + 0.5f));
        }

        public void SetRuinVisual(Tile t, bool lit)
        {
            if (t.structureGo) Destroy(t.structureGo);
            var holder = new GameObject(lit ? "LitBeacon" : "Ruin");
            holder.transform.SetParent(t.root.transform, false);
            t.structureGo = holder;
            if (lit)
            {
                GameAssets.SpawnFit("Pirate/tower-complete-large", holder.transform, Vector3.up * LandTop, 0, HexW * 1.0f, byHeight: true);
                AddLamp(holder.transform, LandTop + HexW * 0.95f, new Color(1f, 0.85f, 0.45f), 4f);
                // sweeping beam: the classic lighthouse silhouette
                var pivot = new GameObject("Sweep").transform;
                pivot.SetParent(holder.transform, false);
                pivot.localPosition = Vector3.up * (LandTop + HexW * 0.95f);
                var ray = GameAssets.Prim(PrimitiveType.Cube, pivot, GameAssets.Mat("Sweep", new Color(1f, 0.9f, 0.55f, 0.22f), unlit: true, transparent: true));
                ray.transform.localScale = new Vector3(0.12f, 0.05f, HexW * 2.2f);
                ray.transform.localPosition = new Vector3(0, 0, HexW * 1.1f);
                ray.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pivot.gameObject.AddComponent<Spin>();
            }
            else
            {
                GameAssets.SpawnFit("Pirate/tower-complete-large", holder.transform, Vector3.up * LandTop, 0, HexW * 1.35f, byHeight: true);
            }
            // A beam visible above the fog: the hook that makes players curious.
            var beam = GameAssets.Prim(PrimitiveType.Cylinder, holder.transform,
                lit ? GameAssets.Mat("BeamLit", new Color(1f, 0.86f, 0.4f, 0.45f), unlit: true, transparent: true)
                    : GameAssets.Mat("BeamDim", new Color(0.65f, 0.85f, 1f, 0.28f), unlit: true, transparent: true));
            beam.transform.localPosition = Vector3.up * 1.6f;
            beam.transform.localScale = new Vector3(0.12f, 1.4f, 0.12f);
            beam.AddComponent<Pulse>();
        }

        public static void AddLamp(Transform parent, float height, Color c, float range)
        {
            var bulb = GameAssets.Prim(PrimitiveType.Sphere, parent, GameAssets.Mat("Bulb", new Color(1f, 0.9f, 0.6f), emission: 3f));
            bulb.transform.localPosition = Vector3.up * height;
            bulb.transform.localScale = Vector3.one * 0.18f;
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(parent, false);
            lgo.transform.localPosition = Vector3.up * height;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }

        // ---------------- fog & light ----------------

        /// Returns tiles that became visible.
        public List<Tile> Reveal(Hex center, int r, bool instant = false)
        {
            var newly = new List<Tile>();
            int ring = 0;
            foreach (var h in Hex.Range(center, r).OrderBy(x => Hex.Distance(x, center)))
            {
                var t = Get(h);
                if (t == null || t.revealed) continue;
                t.revealed = true;
                newly.Add(t);
                ring = Hex.Distance(h, center);
                if (instant) { if (t.fog) t.fog.SetActive(false); }
                else StartCoroutine(Clear(t, ring * 0.08f));
            }
            return newly;
        }

        IEnumerator Clear(Tile t, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (t.fog)
            {
                foreach (Transform c in t.fog.transform)
                {
                    StartCoroutine(Tween.Scale(c, c.localScale, Vector3.zero, 0.35f, back: false));
                    StartCoroutine(Tween.Move(c, c.position + Vector3.up * 0.4f, 0.35f));
                }
                yield return new WaitForSeconds(0.4f);
                if (t.fog) t.fog.SetActive(false);
            }
        }

        public void LightArea(Hex center, int r)
        {
            foreach (var h in Hex.Range(center, r))
            {
                var t = Get(h);
                if (t != null) t.lit = true;
            }
        }

        public bool IsFrontier(Hex h)
        {
            var t = Get(h);
            if (t == null) return false;
            if (t.revealed) return true;
            return h.Neighbors().Any(n => Get(n)?.revealed == true);
        }

        // ---------------- highlights ----------------

        public void ClearHighlights()
        {
            foreach (var t in tiles.Values)
                if (t.highlight) { Destroy(t.highlight); t.highlight = null; }
        }

        public void Highlight(IEnumerable<Hex> cells, Color c)
        {
            var m = GameAssets.Mat("HL" + ColorUtility.ToHtmlStringRGB(c), new Color(c.r, c.g, c.b, 0.5f), unlit: true, transparent: true);
            foreach (var h in cells)
            {
                var t = Get(h);
                if (t == null) continue;
                var go = GameAssets.Prim(PrimitiveType.Cylinder, t.root.transform, m);
                go.transform.localPosition = Vector3.up * (t.revealed ? 0.25f : 0.9f);
                go.transform.localScale = new Vector3(layout.size * 1.3f, 0.01f, layout.size * 1.3f);
                go.AddComponent<Pulse>();
                t.highlight = go;
            }
        }
    }

    public class Bob : MonoBehaviour
    {
        float seed; Vector3 basePos;
        void Start() { seed = Random.value * 10f; basePos = transform.localPosition; }
        void Update() => transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 0.8f + seed) * 0.04f;
    }

    public class Pulse : MonoBehaviour
    {
        Vector3 s; float seed;
        void Start() { s = transform.localScale; seed = Random.value * 6f; }
        void Update()
        {
            float k = 1f + Mathf.Sin(Time.time * 3f + seed) * 0.08f;
            transform.localScale = new Vector3(s.x * k, s.y, s.z * k);
        }
    }
}



