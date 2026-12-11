using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fener
{
    public enum PirateKind { Small, Big, Ghost, Fast, Gunner, Kraken }

    public class Pirate
    {
        public PirateKind kind;
        public int hp = 1, maxHp = 1;
        public Hex hex;
        public Hex? next;          // telegraphed move, shown as an arrow
        public bool firing;        // gunner: will shoot the port this turn
        public int stunned;        // smoke bomb: turns left without moving
        public GameObject go, flag, stunFx;
        public LineRenderer arrow;
        public bool dead;
        public int tick;           // kraken: turns lived (moves every other turn)
        public TextMesh hpText;

        public int Damage => kind == PirateKind.Kraken ? 3 : kind == PirateKind.Big ? 2 : 1;
        public int Speed => kind == PirateKind.Fast ? 2 : 1;

        public string Name => kind switch
        {
            PirateKind.Big => Loc.T("Büyük Korsan", "Big Pirate"),
            PirateKind.Ghost => Loc.T("Hayalet Gemi", "Ghost Ship"),
            PirateKind.Fast => Loc.T("Hızlı Korsan", "Fast Pirate"),
            PirateKind.Gunner => Loc.T("Topçu Gemisi", "Gunboat"),
            PirateKind.Kraken => Loc.T("KRAKEN", "KRAKEN"),
            _ => Loc.T("Korsan", "Pirate"),
        };

        public string Info => kind switch
        {
            PirateKind.Big => Loc.T("2 can. Limana çarparsa 2 hasar verir.", "2 health. Deals 2 damage if it reaches the port."),
            PirateKind.Ghost => Loc.T("Işıktan korkmaz, ışıkta batmaz. Sadece topla durur.", "Ignores light and won't sink in it. Only cannons stop it."),
            PirateKind.Fast => Loc.T("Her tur 2 kare ilerler.", "Moves 2 tiles every turn."),
            PirateKind.Kraken => Loc.T("Bölge canavarı! Çok canı var, ışıkta batmaz ama ışığa giremez. İki turda bir ilerler, 3 turda bir yanına korsan çağırır. Limana ulaşırsa 3 hasar! Kazanmak için onu da batırmalısın.", "Region boss! Lots of health; light won't sink it but it can't enter light. Moves every other turn and calls a pirate every 3 turns. Deals 3 damage at the port! You must sink it to win."),
            PirateKind.Gunner => Loc.T("Limana 2 kare yaklaşınca durur ve her tur 1 hasar atar.", "Stops 2 tiles from the port and shoots it for 1 every turn."),
            _ => Loc.T("Limana doğru her tur 1 kare ilerler.", "Moves 1 tile toward the port every turn."),
        };
    }

    /// Pirate ships: pathfinding, telegraphed intent, movement, attacks.
    public class PirateFleet : MonoBehaviour
    {
        public readonly List<Pirate> ships = new();
        Board board;

        public void Init(Board b) => board = b;

        public bool Occupied(Hex h) => ships.Any(s => !s.dead && s.hex == h);
        public Pirate At(Hex h) => ships.FirstOrDefault(s => !s.dead && s.hex == h);

        bool Passable(Hex h, Pirate self)
        {
            var t = board.Get(h);
            return t != null && t.IsWater && t.buoy == 0 && (!t.lit || self.kind == PirateKind.Ghost) && !ships.Any(s => s != self && !s.dead && s.hex == h);
        }

        /// Picks a ship type for this level's chapter.
        public Pirate SpawnRandom(Hex h, System.Random rng = null, bool allowGhost = true)
        {
            double r = rng?.NextDouble() ?? Random.value;
            var d = board.def;
            PirateKind kind = PirateKind.Small;
            if (allowGhost && (r -= d.ghostChance) < 0) kind = PirateKind.Ghost;
            else if ((r -= d.bigChance) < 0) kind = PirateKind.Big;
            else if ((r -= d.gunnerChance) < 0) kind = PirateKind.Gunner;
            else if ((r -= d.fastChance) < 0) kind = PirateKind.Fast;
            return Spawn(h, kind);
        }

        public Pirate Spawn(Hex h, PirateKind kind = PirateKind.Small)
        {
            int hp = kind == PirateKind.Kraken ? 4 + board.def.chapterIndex * 2 : kind == PirateKind.Big ? 2 : 1;
            var p = new Pirate { hex = h, kind = kind, hp = hp, maxHp = hp };
            p.go = new GameObject("Pirate");
            p.go.transform.SetParent(board.transform, false);
            p.go.transform.position = board.Pos(h);
            string shipModel = kind switch
            {
                PirateKind.Big => "Pirate/ship-pirate-large",
                PirateKind.Ghost => "Pirate/ship-ghost",
                PirateKind.Fast => "Pirate/boat-row-large",
                PirateKind.Gunner => "Pirate/ship-pirate-medium",
                _ => "Pirate/ship-pirate-small",
            };
            float size = kind switch { PirateKind.Big => 1.0f, PirateKind.Fast => 0.7f, _ => 0.85f };
            var model = kind == PirateKind.Kraken ? BuildKraken(p.go.transform)
                : GameAssets.SpawnFit(shipModel, p.go.transform, Vector3.up * (Board.WaterTop - 0.03f), 0, Board.HexW * size);
            model.AddComponent<Bob>();
            if (p.maxHp > 2)
            {
                var tgo = new GameObject("Hp");
                tgo.transform.SetParent(p.go.transform, false);
                tgo.transform.localPosition = Vector3.up * (kind == PirateKind.Kraken ? 1.9f : 1.35f);
                tgo.AddComponent<Billboard>();
                p.hpText = tgo.AddComponent<TextMesh>();
                p.hpText.font = GameAssets.FontBold; p.hpText.GetComponent<MeshRenderer>().material = GameAssets.FontBold.material;
                p.hpText.anchor = TextAnchor.MiddleCenter; p.hpText.characterSize = 0.05f; p.hpText.fontSize = 64;
                p.hpText.color = new Color(1f, 0.35f, 0.4f);
                UpdateHp(p);
            }
            if (kind == PirateKind.Gunner)
                GameAssets.SpawnFit("Pirate/cannon", model.transform, Vector3.up * 0.25f, 0, Board.HexW * 0.3f);

            // flag on a pole that pokes out of the fog, so you can sense danger you can't see
            p.flag = GameAssets.SpawnFit("Pirate/flag-pirate-high", p.go.transform, Vector3.up * 0.3f, 0, Board.HexW * 1.25f, byHeight: true);

            var lr = new GameObject("Intent").AddComponent<LineRenderer>();
            lr.transform.SetParent(p.go.transform, false);
            lr.material = GameAssets.Mat("Intent", new Color(1f, 0.25f, 0.2f, 0.9f), unlit: true, transparent: true);
            lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.09f), new Keyframe(0.75f, 0.09f), new Keyframe(0.77f, 0.22f), new Keyframe(1, 0f));
            lr.positionCount = 2;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.arrow = lr;

            ships.Add(p);
            StartCoroutine(Tween.Scale(p.go.transform, Vector3.zero, Vector3.one, 0.4f));
            return p;
        }

        static void UpdateHp(Pirate p) { if (p.hpText) p.hpText.text = "♥ " + p.hp + "/" + p.maxHp; }

        /// The boss: a purple head and curling tentacles, built from primitives.
        static GameObject BuildKraken(Transform parent)
        {
            var root = new GameObject("Kraken");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.up * (Board.WaterTop - 0.05f);
            root.transform.localScale = Vector3.one * 1.7f;
            var skin = GameAssets.Mat("KrakenSkin", new Color(0.55f, 0.25f, 0.62f));
            var eye = GameAssets.Mat("KrakenEye", new Color(1f, 0.85f, 0.2f), unlit: true);
            var head = GameAssets.Prim(PrimitiveType.Sphere, root.transform, skin);
            head.transform.localScale = new Vector3(0.55f, 0.7f, 0.55f);
            head.transform.localPosition = Vector3.up * 0.25f;
            for (int s = -1; s <= 1; s += 2)
            {
                var e = GameAssets.Prim(PrimitiveType.Sphere, root.transform, eye);
                e.transform.localScale = Vector3.one * 0.12f;
                e.transform.localPosition = new Vector3(s * 0.13f, 0.38f, -0.24f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 30f;
                var arm = new GameObject("Arm").transform;
                arm.SetParent(root.transform, false);
                arm.localRotation = Quaternion.Euler(0, a, 0);
                for (int k = 0; k < 3; k++)
                {
                    var seg = GameAssets.Prim(PrimitiveType.Sphere, arm, skin);
                    float sz = 0.2f - k * 0.05f;
                    seg.transform.localScale = Vector3.one * sz;
                    seg.transform.localPosition = new Vector3(0, 0.05f + k * 0.12f, 0.3f + k * 0.13f);
                }
                arm.gameObject.AddComponent<Wiggle>().phase = i;
            }
            return root;
        }

        bool InGunRange(Pirate p) => p.kind == PirateKind.Gunner && Hex.Distance(p.hex, board.port) <= 2;

        /// Shortest sea route toward the port (BFS). Returns the first step, or null if blocked.
        public Hex? NextStep(Pirate p)
        {
            if (Hex.Distance(p.hex, board.port) <= 1) return board.port; // attack!
            var prev = new Dictionary<Hex, Hex>();
            var q = new Queue<Hex>();
            q.Enqueue(p.hex); prev[p.hex] = p.hex;
            Hex? goal = null;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (Hex.Distance(c, board.port) == 1) { goal = c; break; }
                foreach (var n in c.Neighbors())
                {
                    if (prev.ContainsKey(n) || !Passable(n, p)) continue;
                    prev[n] = c; q.Enqueue(n);
                }
            }
            if (goal == null) return null;
            var step = goal.Value;
            while (prev[step] != p.hex) step = prev[step];
            return step;
        }

        /// Damage the port takes if the pirates act right now (shown as "Threat" in the HUD).
        public int Threat()
        {
            int dmg = 0;
            foreach (var p in ships.Where(s => !s.dead && s.stunned == 0))
            {
                if (Resting(p)) continue;
                if (InGunRange(p)) { dmg += 1; continue; }
                int d = Hex.Distance(p.hex, board.port);
                if (d <= p.Speed && p.next != null) dmg += p.Damage;
            }
            return dmg;
        }

        public void RefreshIntents()
        {
            foreach (var p in ships.Where(s => !s.dead))
            {
                var revealed = board.Get(p.hex)?.revealed ?? false;
                p.flag.SetActive(!revealed && board.def.weather != Weather.Night);
                if (p.stunFx) p.stunFx.SetActive(p.stunned > 0);
                p.firing = InGunRange(p);
                p.next = p.firing ? board.port : NextStep(p);
                if (p.next == null || p.stunned > 0 || Resting(p)) { p.arrow.enabled = false; continue; }
                p.arrow.enabled = true;
                Vector3 a = board.Pos(p.hex), b = board.Pos(p.next.Value);
                Vector3 dir = (b - a);
                float h = revealed ? 0.45f : 1.0f;
                float reach = p.firing ? 0.85f : p.kind == PirateKind.Fast ? 1.5f : 0.8f;
                p.arrow.SetPosition(0, a + dir.normalized * 0.15f + Vector3.up * h);
                p.arrow.SetPosition(1, a + (p.firing ? dir * reach : dir * reach) + Vector3.up * h);
                p.go.transform.GetChild(0).rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0, 180, 0);
            }
        }

        public void Stun(Pirate p)
        {
            p.stunned = 1;
            if (!p.stunFx)
            {
                p.stunFx = GameAssets.Prim(PrimitiveType.Sphere, p.go.transform, GameAssets.Mat("Smoke", new Color(0.7f, 0.65f, 0.85f, 0.75f), unlit: true, transparent: true));
                p.stunFx.transform.localPosition = Vector3.up * 0.45f;
                p.stunFx.transform.localScale = new Vector3(0.7f, 0.4f, 0.7f);
                p.stunFx.AddComponent<Pulse>();
            }
            p.stunFx.SetActive(true);
            p.arrow.enabled = false;
        }

        /// Moves every ship. Calls hits(damage to the port).
        public IEnumerator Advance(System.Action<int> hits)
        {
            int dmg = 0;
            // ships nearest the port go first so they don't block each other
            foreach (var p in ships.Where(s => !s.dead).OrderBy(s => Hex.Distance(s.hex, board.port)).ToList())
            {
                if (p.stunned > 0) { p.stunned--; continue; }
                if (p.kind == PirateKind.Kraken)
                {
                    p.tick++;
                    if (p.tick % 3 == 0) Summon(p);
                    if (p.tick % 2 == 1 && Hex.Distance(p.hex, board.port) > 1) continue; // resting this turn
                }
                if (InGunRange(p))
                {
                    dmg += 1;
                    Sfx.Boom();
                    Fx.Burst(p.go.transform.position + Vector3.up * 0.4f, new Color(1f, 0.7f, 0.3f), 14);
                    Fx.Burst(board.Pos(board.port) + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.2f), 16);
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }
                for (int s = 0; s < p.Speed && !p.dead; s++)
                {
                    var step = NextStep(p);
                    if (step == null) break;
                    if (step.Value == board.port)
                    {
                        dmg += p.Damage;
                        p.arrow.enabled = false;
                        yield return Tween.Move(p.go.transform, Vector3.Lerp(board.Pos(p.hex), board.Pos(board.port), 0.45f), 0.25f);
                        Sfx.Boom();
                        Fx.Burst(board.Pos(board.port) + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.2f));
                        Kill(p);
                        break;
                    }
                    p.hex = step.Value;
                    p.arrow.enabled = false;
                    yield return Tween.Move(p.go.transform, board.Pos(step.Value), 0.28f);
                    if (InGunRange(p)) break;
                }
            }
            yield return new WaitForSeconds(0.25f);
            hits(dmg);
        }

        void Summon(Pirate k)
        {
            var spot = k.hex.Neighbors().Where(n => Passable(n, k)).OrderBy(_ => Random.value).Cast<Hex?>().FirstOrDefault();
            if (spot == null) return;
            Fx.Burst(board.Pos(spot.Value) + Vector3.up * 0.2f, new Color(0.6f, 0.3f, 0.7f), 20);
            Spawn(spot.Value);
        }

        /// True when this Kraken will skip its move this turn.
        public bool Resting(Pirate p) => p.kind == PirateKind.Kraken && (p.tick + 1) % 2 == 1 && Hex.Distance(p.hex, board.port) > 1;

        /// Cannon hit. Big ships take two. Returns true if it sank.
        public bool Hit(Pirate p)
        {
            p.hp--;
            UpdateHp(p);
            if (p.hp <= 0) { Kill(p); return true; }
            Fx.Burst(p.go.transform.position + Vector3.up * 0.3f, new Color(0.4f, 0.3f, 0.25f), 20);
            StartCoroutine(Tween.Scale(p.go.transform, Vector3.one * 0.8f, Vector3.one, 0.35f));
            return false;
        }

        /// Wind: every ship drifts one tile away from the port, if it can.
        public IEnumerator PushAll()
        {
            foreach (var p in ships.Where(s => !s.dead && s.kind != PirateKind.Kraken).OrderByDescending(s => Hex.Distance(s.hex, board.port)).ToList())
            {
                var best = p.hex.Neighbors()
                    .Where(n => Passable(n, p) && Hex.Distance(n, board.port) > Hex.Distance(p.hex, board.port))
                    .OrderBy(_ => Random.value).Cast<Hex?>().FirstOrDefault();
                if (best == null) continue;
                p.hex = best.Value;
                StartCoroutine(Tween.Move(p.go.transform, board.Pos(best.Value), 0.4f));
            }
            yield return new WaitForSeconds(0.45f);
        }

        public void Kill(Pirate p, bool splash = true)
        {
            if (p.dead) return;
            p.dead = true;
            if (p.arrow) p.arrow.enabled = false;
            if (splash)
            {
                Sfx.Splash(); Fx.Burst(p.go.transform.position + Vector3.up * 0.2f, new Color(0.8f, 0.95f, 1f));
                // a little floating wreckage that drifts and fades out
                for (int i = 0; i < 2; i++)
                {
                    var off = new Vector3(Random.Range(-0.25f, 0.25f), 0, Random.Range(-0.25f, 0.25f));
                    var deb = GameAssets.SpawnFit(i == 0 ? "Pirate/crate" : "Pirate/barrel", board.transform, board.transform.InverseTransformPoint(p.go.transform.position) + off + Vector3.up * (Board.WaterTop - 0.04f), Random.Range(0, 360), Board.HexW * 0.18f);
                    if (deb) { deb.AddComponent<Bob>(); StartCoroutine(SinkLater(deb, 3.5f + i)); }
                }
            }
            StartCoroutine(Tween.SinkAndDestroy(p.go));
        }

        IEnumerator SinkLater(GameObject g, float t) { yield return new WaitForSeconds(t); if (g) StartCoroutine(Tween.SinkAndDestroy(g)); }

        /// Lit tiles sink anything in them.
        public int SinkInLight()
        {
            int n = 0;
            foreach (var p in ships.Where(s => !s.dead).ToList())
                if (board.Get(p.hex).lit && p.kind != PirateKind.Ghost && p.kind != PirateKind.Kraken) { Kill(p); n++; }
            return n;
        }

        public int Alive => ships.Count(s => !s.dead);
    }

    public class Wiggle : MonoBehaviour
    {
        public float phase;
        void Update() => transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.2f + phase) * 14f, transform.localEulerAngles.y, 0);
    }

    public class Spin : MonoBehaviour
    {
        void Update() => transform.Rotate(0, 40f * Time.deltaTime, 0, Space.Self);
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { if (Camera.main) transform.rotation = Camera.main.transform.rotation; }
    }

    /// Small particle bursts, built in code.
    public static class Fx
    {
        public static void Burst(Vector3 pos, Color c, int count = 18)
        {
            var go = new GameObject("Burst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.5f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = c;
            main.gravityModifier = 0.8f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = GameAssets.ParticleMat();
            ps.Play();
        }
    }
}
