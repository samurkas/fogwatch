using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fener
{
    /// Turn flow: your turn (oil + 5 cards, play as many as you can afford) -> End Turn -> pirates act -> repeat.
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager I;

        Board board;
        PirateFleet fleet;
        Camera cam;
        LevelDef level;

        // deck-building state for the current level
        readonly List<CardType> drawPile = new();
        readonly List<CardType> discard = new();
        readonly List<CardType> hand = new();
        int selected = -1;
        int oil, portHp, turn;
        bool busy, playing;
        int gustIn;
        UnityEngine.UI.Button adContinue;
        bool continueUsed, continueGranted;   // rewarded continue: once per level

        /// Back into the level after a watched ad: port gets 2 hearts and it's the player's turn.
        void ContinueAfterAd()
        {
            continueUsed = true; continueGranted = false;
            endPanel.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            portHp = Mathf.Min(MaxHp, 2);
            playing = true; busy = true;
            FloatText(board.Pos(board.port) + Vector3.up * 0.8f, "+2 ♥", new Color(0.4f, 1f, 0.5f));
            RefreshUI();
            StartCoroutine(StartPlayerTurn());
        }   // storm: enemy turns until the next gale
        public const int BaseHp = 5, MaxHand = 8, BaseOil = 2, OilCap = 6;
        public static int MaxHp => BaseHp + Upgrades.Level("hull") + Captains.HpMod;
        static int HandSize => 5 + Upgrades.Level("hand") + Captains.HandMod;

        int LitRuins => board.ruins.Count(r => board.Get(r).structure == Structure.RuinLit);
        int MaxOil => Mathf.Min(OilCap, BaseOil + LitRuins + Captains.OilMod);

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            SetupWorld();
            gameObject.AddComponent<Sfx>();
            canvas = UIKit.CreateCanvas(transform);
            BuildHud();
            BuildMenu();
            BuildEnd();
            Achievements.Unlocked += OnAchievement;
            ShowMenu();
        }

        void OnDestroy()
        {
            Achievements.Unlocked -= OnAchievement;
            if (board) Destroy(board.gameObject);
        }

        /// UI text is written once when built, so a language change rebuilds the whole game object.
        public void SetLanguage(bool en)
        {
            Loc.EN = en;
            Destroy(gameObject);
            new GameObject("Game").AddComponent<GameManager>();
        }

        // ============================ level flow ============================

        public void StartLevel(int n) => StartLevel(LevelDef.Get(n));
        public void StartDaily() => StartLevel(LevelDef.Daily(System.DateTime.Now));

        // Endless run: the deck grows with your picks between waves; port damage carries over.
        int endlessWave, carryHp;
        readonly List<CardType> runDeck = new();
        public void StartEndless()
        {
            endlessWave = 1; carryHp = MaxHp;
            runDeck.Clear(); runDeck.AddRange(LevelDef.StarterDeck(LevelDef.PerChapter + 1, 1));
            StartLevel(LevelDef.Endless(1));
        }
        void NextWave()
        {
            endlessWave++;
            carryHp = Mathf.Min(MaxHp, portHp + 1);
            StartLevel(LevelDef.Endless(endlessWave));
        }

        public void StartLevel(LevelDef def)
        {
            StopAllCoroutines();
            CloseOverlays();
            if (board) Destroy(board.gameObject);
            level = def;
            cam.backgroundColor = def.chapter.sea;

            var root = new GameObject("Board");
            board = root.AddComponent<Board>();
            fleet = root.AddComponent<PirateFleet>();
            board.Build(level);
            fleet.Init(board);
            board.LightArea(board.port, 0);
            ResetCameraView();
            ApplyWeather(level.weather);
            Sfx.Mood(level.weather, level.boss);
            gustIn = 3;

            var rng = new System.Random(level.seed + 1);
            var spawns = board.pirateSpawns.OrderBy(_ => rng.Next()).Take(level.pirates);
            foreach (var s in spawns) fleet.SpawnRandom(s, rng, allowGhost: false);
            if (level.boss)
            {
                var lair = board.pirateSpawns.Where(s => !fleet.Occupied(s)).OrderByDescending(s => Hex.Distance(s, board.port)).FirstOrDefault();
                fleet.Spawn(lair, PirateKind.Kraken);
            }
            fleet.RefreshIntents();

            drawPile.Clear(); discard.Clear(); hand.Clear();
            drawPile.AddRange(def.endless ? runDeck : def.deck);
            if (!def.endless) Upgrades.ApplyToDeck(drawPile);
            Shuffle(drawPile, rng);
            // a playable opening: a scout and a lighthouse in the first hand
            MoveToFront(CardType.Scout); MoveToFront(CardType.Lighthouse);

            portHp = def.endless ? Mathf.Max(1, carryHp) : MaxHp;
            turn = 0; selected = -1; busy = true; playing = true;
            continueUsed = false; continueGranted = false; tideRunning = false;
            Ads.SetBanner(false);
            menu.gameObject.SetActive(false);
            endPanel.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            HideDetail();
            RefreshUI();
            StartCoroutine(LevelIntro());
        }

        IEnumerator LevelIntro()
        {
            // chapter intro, then tutorials / "new card" popups, then the first turn
            if (!level.daily && !level.endless && (level.number - 1) % LevelDef.PerChapter == 0 &&
                !Progress.ChapterIntroSeen(level.chapterIndex) && !AutoRunning)
                yield return ChapterIntro(level);
            if (level.boss && !AutoRunning)
            {
                StartCoroutine(Shake(0.6f, 0.12f));
                yield return Banner(Loc.T("BOSS: KRAKEN", "BOSS: KRAKEN"), new Color(0.75f, 0.4f, 0.95f));
                Toast(Loc.T("Tüm fenerleri yak VE Kraken'i batır!", "Light every ruin AND sink the Kraken!"));
            }
            if (level.weather != Weather.Clear && !AutoRunning)
            {
                bool night = level.weather == Weather.Night;
                yield return Banner(night ? Loc.T("GECE", "NIGHT") : Loc.T("FIRTINA", "STORM"), night ? new Color(0.55f, 0.65f, 1f) : new Color(0.7f, 0.8f, 0.9f));
                if (!Tutorial.Seen("wx" + level.weather))
                {
                    Tutorial.Mark("wx" + level.weather);
                    yield return Popup(night ? Loc.T("Gece bölümü", "Night level") : Loc.T("Fırtına bölümü", "Storm level"), night
                        ? Loc.T("Karanlıkta korsan bayrakları sisin üstünden görünmez.\n\nAma fenerlerin ışığı <b>1 kare daha uzağa</b> ulaşır. Işığını akıllıca kullan!",
                                "In the dark, pirate flags don't show above the fog.\n\nBut your lighthouses shine <b>1 tile further</b>. Use your light wisely!")
                        : Loc.T("Daha çok korsan var ve daha sık geliyorlar.\n\nAma <b>her 3 turda bir</b> fırtına bütün gemileri 1 kare geri iter. Bunu hesaba katarak planla!",
                                "More pirates, arriving more often.\n\nBut <b>every 3 turns</b> the storm pushes all ships back 1 tile. Plan around it!"));
                }
            }
            if (!AutoRunning) yield return Tutorial.LevelStart(this);
            yield return StartPlayerTurn(first: true);
        }

        void MoveToFront(CardType c)
        {
            int i = drawPile.IndexOf(c);
            if (i > 0) { drawPile.RemoveAt(i); drawPile.Insert(0, c); }
        }

        static void Shuffle<T>(List<T> l, System.Random r)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        }

        /// Draws n cards; when the draw pile is empty the discard pile is shuffled back in.
        int Draw(int n)
        {
            int drawn = 0;
            for (int i = 0; i < n && hand.Count < MaxHand; i++)
            {
                if (drawPile.Count == 0)
                {
                    if (discard.Count == 0) break;
                    drawPile.AddRange(discard); discard.Clear();
                    Shuffle(drawPile, new System.Random(level.seed + turn * 13 + i));
                }
                hand.Add(drawPile[0]); drawPile.RemoveAt(0);
                drawn++;
            }
            return drawn;
        }

        IEnumerator StartPlayerTurn(bool first = false)
        {
            if (Realtime && !first)
            {
                // real time: only used to resume (e.g. after a rewarded continue)
                tideLeft = TideSeconds; busy = false; tideRunning = false;
                Draw(HandSize - hand.Count);
                fleet.RefreshIntents(); RefreshUI();
                yield break;
            }
            turn++;
            oil = MaxOil + (first ? Upgrades.Level("oil") : 0);
            int before = hand.Count;
            Draw(HandSize - hand.Count);
            freshFrom = before;
            fleet.RefreshIntents();
            RefreshUI();
            if (!AutoRunning) yield return Banner(Loc.T("Senin Sıran", "Your Turn"), new Color(1f, 0.85f, 0.4f));
            if (level.weather == Weather.Storm && gustIn == 1 && !AutoRunning)
                Toast(Loc.T("⛈ Bu turun sonunda fırtına gemileri 1 kare geri itecek.", "⛈ At the end of this turn the storm pushes ships back 1 tile."));
            busy = false;
            if (Realtime) BeginRealtime();
            Tutorial.OnTurnStart(this, first);
        }

        // ============================ input ============================

        void Update()
        {
            if (!board) return;
            HandleCamera();
            TickRealtime();
            if (!playing || busy) return;
            if (!TapReleased(out var pos)) return;

            var ray = cam.ScreenPointToRay(pos);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return;
            float t = (board.transform.position.y - ray.origin.y) / ray.direction.y;
            var hex = board.layout.FromWorld(ray.origin + ray.direction * t - board.transform.position);
            if (board.Get(hex) == null) { if (selected < 0) HideDetail(); return; }
            OnTileTapped(hex);
        }

        void SelectCard(int i)
        {
            if (busy || !playing || i >= hand.Count) return;
            if (!Tutorial.AllowCard(hand[i])) { Sfx.Error(); return; }
            selected = selected == i ? -1 : i;
            board.ClearHighlights();
            if (selected >= 0)
            {
                var c = hand[selected];
                var def = Cards.Def(c);
                ShowCardDetail(def, oil >= def.cost);
                if (def.target != Target.None)
                {
                    var targets = ValidTargets(c).ToList();
                    board.Highlight(targets, def.tint);
                    if (targets.Count == 0) Toast(Loc.T("Bu kart için şu an uygun yer yok.", "No valid spot for this card right now."));
                }
                Tutorial.OnCardSelected(this, c);
            }
            else HideDetail();
            RefreshUI();
        }

        IEnumerable<Hex> ValidTargets(CardType c)
        {
            foreach (var t in board.tiles.Values)
                if (IsValid(c, t.hex)) yield return t.hex;
        }

        bool IsValid(CardType c, Hex h) => CardRules.IsValid(c, h, board, fleet, portHp, MaxHp);

        void OnTileTapped(Hex h)
        {
            if (selected < 0) { ShowTileInfo(h); return; }
            var card = hand[selected];
            var def = Cards.Def(card);
            if (def.target == Target.None) { ShowTileInfo(h); return; }
            if (!IsValid(card, h)) { Sfx.Error(); Toast(CardRules.InvalidReason(card, fleet, portHp, MaxHp)); return; }
            TryPlay(selected, h);
        }

        /// Called by the detail panel's "Play" button for cards without a target.
        void PlaySelectedNoTarget()
        {
            if (selected >= 0 && Cards.Def(hand[selected]).target == Target.None) TryPlay(selected, board.port);
        }

        void TryPlay(int index, Hex h)
        {
            var def = Cards.Def(hand[index]);
            if (oil < def.cost)
            {
                Sfx.Error();
                Toast(Loc.T("Yeterli Yağ yok! Turu bitir ya da daha ucuz bir kart oyna.", "Not enough Oil! End your turn or play a cheaper card."));
                PulseOil();
                return;
            }
            StartCoroutine(PlayCard(index, h));
        }

        // ============================ playing a card ============================

        IEnumerator PlayCard(int index, Hex h)
        {
            busy = true;
            var card = hand[index];
            var def = Cards.Def(card);
            hand.RemoveAt(index);
            if (!def.exhaust) discard.Add(card);
            oil -= def.cost;
            selected = -1;
            board.ClearHighlights();
            HideDetail();
            RefreshUI();
            var t = board.Get(h);
            List<Tile> revealed = new();

            switch (card)
            {
                case CardType.Lighthouse:
                    Sfx.Bell();
                    if (t.structure == Structure.Ruin)
                    {
                        t.structure = Structure.RuinLit;
                        board.SetRuinVisual(t, true);
                        Fx.Burst(board.Pos(h) + Vector3.up, new Color(1f, 0.85f, 0.4f), 50);
                        FloatText(board.Pos(h) + Vector3.up, Loc.T("+1 Yağ / tur", "+1 Oil / turn"), new Color(1f, 0.85f, 0.3f));
                        Haptics.Buzz();
                    }
                    else
                    {
                        t.structure = Structure.Lighthouse;
                        var holder = new GameObject("Lighthouse");
                        holder.transform.SetParent(t.root.transform, false);
                        GameAssets.SpawnFit("Pirate/tower-complete-small", holder.transform, Vector3.up * Board.LandTop, 0, Board.HexW * 0.75f, byHeight: true);
                        Board.AddLamp(holder.transform, Board.LandTop + Board.HexW * 0.72f, new Color(1f, 0.85f, 0.5f), 3f);
                        t.structureGo = holder;
                        StartCoroutine(Tween.Scale(holder.transform, Vector3.zero, Vector3.one, 0.45f));
                    }
                    int lr = level.weather == Weather.Night ? 2 : 1;
                    board.LightArea(h, lr);
                    revealed = board.Reveal(h, lr + 1);
                    int sunk = fleet.SinkInLight();
                    if (sunk > 0)
                    {
                        Toast(Loc.T($"Fener ışığı {sunk} gemiyi batırdı!", $"The light sank {sunk} ship(s)!"));
                        Achievements.Add("sunk", sunk); Achievements.Add("lightSunk", sunk);
                    }
                    break;

                case CardType.Scout:
                    Sfx.Reveal();
                    revealed = board.Reveal(h, Captains.ScoutRadius);
                    break;

                case CardType.Cannon:
                    yield return Fire(fleet.At(h));
                    break;

                case CardType.Volley:
                    foreach (var p in fleet.ships.Where(s => !s.dead && Hex.Distance(s.hex, h) <= 2).ToList())
                        yield return Fire(p, 0.12f);
                    break;

                case CardType.Smoke:
                {
                    var p = fleet.At(h);
                    Sfx.Play("Audio/UI/minimize_004", 0.8f);
                    Fx.Burst(board.Pos(h) + Vector3.up * 0.5f, new Color(0.75f, 0.7f, 0.9f), 30);
                    fleet.Stun(p);
                    FloatText(board.Pos(h) + Vector3.up * 0.6f, Loc.T("Durdu!", "Stalled!"), new Color(0.85f, 0.8f, 1f));
                    break;
                }

                case CardType.Buoy:
                    Sfx.Splash();
                    t.buoy = 3;
                    if (t.buoyGo) Destroy(t.buoyGo);
                    t.buoyGo = GameAssets.SpawnFit("Pirate/barrel", t.root.transform, Vector3.up * (Board.WaterTop - 0.02f), Random.Range(0, 360), Board.HexW * 0.35f, byHeight: true);
                    t.buoyGo.AddComponent<Bob>();
                    StartCoroutine(Tween.Scale(t.buoyGo.transform, Vector3.zero, t.buoyGo.transform.localScale, 0.35f));
                    break;

                case CardType.Wind:
                    Sfx.Play("Audio/UI/maximize_008", 0.8f);
                    Fx.Burst(board.Pos(board.port) + Vector3.up * 0.5f, new Color(0.8f, 1f, 0.9f), 40);
                    yield return fleet.PushAll();
                    break;

                case CardType.Repair:
                    Sfx.Confirm();
                    portHp = Mathf.Min(MaxHp, portHp + 1);
                    Fx.Burst(board.Pos(board.port) + Vector3.up * 0.5f, new Color(0.6f, 1f, 0.6f), 30);
                    FloatText(board.Pos(board.port) + Vector3.up * 0.6f, "+1 ♥", new Color(0.5f, 1f, 0.5f));
                    break;

                case CardType.Oil:
                    Sfx.Confirm();
                    oil += 2;
                    PulseOil();
                    break;

                case CardType.Logbook:
                    Sfx.Play("Audio/UI/scroll_002", 0.8f);
                    freshFrom = hand.Count;
                    Draw(2);
                    break;
            }

            if (revealed.Count > 0) Sfx.Reveal();
            RefreshUI();
            yield return new WaitForSeconds(0.35f);
            yield return ResolveSecrets(revealed);
            fleet.RefreshIntents();
            RefreshUI();
            Tutorial.OnCardPlayed(this, card);

            if (CheckWin()) yield break;
            if (Realtime)
            {
                // the played card is replaced right away: your hand never runs dry
                freshFrom = hand.Count;
                Draw(HandSize - hand.Count);
                RefreshUI();
            }
            busy = false;
            if (AutoRunning || Realtime) yield break;
            // gentle nudge when nothing else can be done
            if (!hand.Any(CanPlayNow)) Toast(Loc.T("Oynanacak kart kalmadı: Turu Bitir!", "Nothing left to play: End Turn!"));
        }

        IEnumerator Fire(Pirate p, float wait = 0.25f)
        {
            if (p == null) yield break;
            Sfx.Boom();
            var pos = board.Pos(p.hex);
            Fx.Burst(pos + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), 30);
            FloatText(pos + Vector3.up * 0.6f, "-1", new Color(1f, 0.4f, 0.3f));
            StartCoroutine(Shake(0.15f, 0.06f));
            bool kraken = p.kind == PirateKind.Kraken;
            if (fleet.Hit(p))
            {
                Achievements.Add("sunk");
                if (kraken) { Achievements.Add("kraken"); StartCoroutine(Shake(0.5f, 0.2f)); Toast(Loc.T("KRAKEN BATTI!", "THE KRAKEN IS DOWN!")); CheckWinLater(); }
            }
            else Toast(kraken ? Loc.T($"Kraken yaralandı! Kalan can: {p.hp}", $"Kraken wounded! Health left: {p.hp}")
                              : Loc.T("Büyük gemi hasar aldı! Bir atış daha gerek.", "Big ship damaged! One more shot needed."));
            yield return new WaitForSeconds(wait);
        }

        bool CanPlayNow(CardType c) => oil >= Cards.Def(c).cost && CardRules.HasAnyTarget(c, board, fleet, portHp, MaxHp);

        IEnumerator ResolveSecrets(List<Tile> tiles)
        {
            foreach (var t in tiles)
            {
                switch (t.secret)
                {
                    case Secret.Treasure:
                    {
                        var chest = GameAssets.SpawnFit("Pirate/chest", t.root.transform, Vector3.up * Board.LandTop, Random.Range(0, 360), Board.HexW * 0.32f);
                        StartCoroutine(Tween.Scale(chest.transform, Vector3.zero, chest.transform.localScale, 0.4f));
                        Fx.Burst(board.Pos(t.hex) + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.3f), 24);
                        Sfx.Confirm();
                        oil += 1;
                        freshFrom = hand.Count;
                        Draw(1);
                        FloatText(board.Pos(t.hex) + Vector3.up * 0.6f, Loc.T("+1 Yağ  +1 Kart", "+1 Oil  +1 Card"), new Color(1f, 0.9f, 0.4f));
                        Achievements.Add("treasure");
                        RefreshUI();
                        yield return new WaitForSeconds(0.4f);
                        break;
                    }
                    case Secret.Wreck:
                    {
                        GameAssets.SpawnFit("Pirate/ship-wreck", t.root.transform, Vector3.up * (Board.WaterTop - 0.05f), Random.Range(0, 360), Board.HexW * 0.7f);
                        freshFrom = hand.Count;
                        if (hand.Count < MaxHand) hand.Add(CardType.Cannon); else discard.Add(CardType.Cannon);
                        Sfx.Confirm();
                        FloatText(board.Pos(t.hex) + Vector3.up * 0.6f, Loc.T("+1 Top Atışı", "+1 Cannon"), new Color(1f, 0.6f, 0.5f));
                        RefreshUI();
                        yield return new WaitForSeconds(0.4f);
                        break;
                    }
                    case Secret.Ambush:
                        if (!t.lit && !fleet.Occupied(t.hex))
                        {
                            fleet.SpawnRandom(t.hex);
                            Sfx.Error();
                            Toast(Loc.T("Pusu! Sisin içinde bir korsan saklanıyormuş!", "Ambush! A pirate was hiding in the fog!"));
                            yield return new WaitForSeconds(0.4f);
                        }
                        break;
                }
                t.secret = Secret.None;
            }
        }

        // ============================ end of turn ============================

        public void EndTurn()
        {
            if (busy || !playing) return;
            selected = -1;
            board.ClearHighlights();
            HideDetail();
            busy = true;
            Tutorial.OnEndTurn(this);
            StartCoroutine(EnemyTurn());
        }

        /// Turns until the next reinforcement ship appears (0 = none planned).
        int TurnsToSpawn => level.spawnEvery <= 0 ? 0 : level.spawnEvery - (turn % level.spawnEvery);

        IEnumerator EnemyTurn()
        {
            if (!Realtime) { discard.AddRange(hand); hand.Clear(); }
            RefreshUI();
            if (fleet.Alive > 0 && !AutoRunning && !Realtime) yield return Banner(Loc.T("Korsan Sırası", "Pirate Turn"), new Color(1f, 0.45f, 0.4f));

            int dmg = 0;
            yield return fleet.Advance(h => dmg = h);
            if (level.weather == Weather.Storm && --gustIn <= 0 && portHp > dmg)
            {
                gustIn = 3;
                if (!AutoRunning) { Toast(Loc.T("Fırtına! Rüzgâr gemileri geri itti.", "Storm! The gale pushed the ships back.")); StartCoroutine(Shake(0.3f, 0.08f)); }
                yield return fleet.PushAll();
            }
            if (dmg > 0)
            {
                portHp = Mathf.Max(0, portHp - dmg);
                StartCoroutine(Shake(0.35f, 0.15f));
                FloatText(board.Pos(board.port) + Vector3.up * 0.8f, $"-{dmg} ♥", new Color(1f, 0.3f, 0.3f));
                Haptics.Buzz();
            }

            // buoys wear out
            foreach (var t in board.tiles.Values.Where(x => x.buoy > 0))
                if (--t.buoy == 0 && t.buoyGo) StartCoroutine(Tween.SinkAndDestroy(t.buoyGo));

            // reinforcements from the dark
            if (level.spawnEvery > 0 && turn % level.spawnEvery == 0)
            {
                var free = board.pirateSpawns.Where(s => !fleet.Occupied(s) && !board.Get(s).lit).ToList();
                if (free.Count > 0)
                {
                    fleet.SpawnRandom(free[Random.Range(0, free.Count)]);
                    Toast(Loc.T("Ufukta yeni bir korsan gemisi belirdi!", "A new pirate ship on the horizon!"));
                }
            }
            fleet.RefreshIntents();
            RefreshUI();

            if (portHp <= 0) { EndLevel(false, Loc.T("Liman düştü!", "The port has fallen!")); yield break; }
            if (Realtime) yield break;   // the tide loop carries on
            yield return StartPlayerTurn();
        }

        void CheckWinLater() => StartCoroutine(CheckWinSoon());
        IEnumerator CheckWinSoon() { yield return new WaitForSeconds(0.6f); if (playing) CheckWin(); }

        bool CheckWin()
        {
            if (board.ruins.All(r => board.Get(r).structure == Structure.RuinLit) && !fleet.ships.Any(s => !s.dead && s.kind == PirateKind.Kraken))
            {
                EndLevel(true, null);
                return true;
            }
            return false;
        }

        static int StarsFor(int hp) => hp >= MaxHp ? 3 : hp >= MaxHp - 2 ? 2 : 1; // full health = 3 stars

        void EndLevel(bool win, string reason)
        {
            playing = false; busy = false;
            board.ClearHighlights();
            HideDetail();
            int stars = win ? StarsFor(portHp) : 0;
            if (win)
            {
                if (!AutoRunning)
                {
                    if (level.endless) Progress.EndlessBest = Mathf.Max(Progress.EndlessBest, endlessWave);
                    else if (level.daily) Progress.CompleteDaily(stars);
                    else Progress.Complete(level.number, stars);
                }
                TutLevelWon();
                Achievements.Add("wins");
                Achievements.Add("ruins", board.ruins.Count);
                if (portHp == MaxHp) Achievements.Add("flawless");
                Achievements.Set("stars", Progress.TotalStars);
                Achievements.Set("streak", Progress.DailyStreak);
                Achievements.Set("chapters", Progress.ChaptersDone);
                if (level.endless) Achievements.Set("endless", endlessWave);
                Sfx.Confirm();
            }
            else
            {
                if (level.endless && !AutoRunning) Progress.EndlessBest = Mathf.Max(Progress.EndlessBest, endlessWave - 1);
                Sfx.Error();
            }
            Haptics.Buzz();
            StartCoroutine(ShowEnd(win, stars, reason));
        }
    }

    /// Creates the game automatically in whatever scene is opened.
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindAnyObjectByType<GameManager>()) return;
            new GameObject("Game").AddComponent<GameManager>();
        }
    }
}
