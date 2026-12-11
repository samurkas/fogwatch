using System;
using UnityEngine;

namespace Fener
{
    /// A chapter = a themed sea with its own look and a new idea.
    public class Chapter
    {
        public string nameTr, introTr, nameEn, introEn;
        public string name => Loc.T(nameTr, nameEn);
        public string intro => Loc.T(introTr, introEn);
        public string[] land;
        public Color sea;

        public static readonly Chapter[] All =
        {
            new Chapter { nameTr = "Tropik Adalar", introTr = "Sakin sular... ama sis hiç dağılmıyor.\nFenerlerini kur, limanını koru.", nameEn = "Tropical Isles", introEn = "Calm waters... but the fog never lifts.\nBuild lights, guard your port.",
                land = new[] { "grass", "grass", "grass-forest", "grass-hill", "sand" },
                sea = new Color(0.18f, 0.45f, 0.64f) },
            new Chapter { nameTr = "Çöl Kıyıları", introTr = "Hızlı korsanlar her tur 2 kare gider.\nYeni kartlar: Rüzgar ve Sis Bombası.", nameEn = "Desert Coasts", introEn = "Fast pirates sail 2 tiles a turn.\nNew cards: Wind and Smoke Bomb.",
                land = new[] { "sand", "sand", "sand-desert", "sand-rocks", "dirt" },
                sea = new Color(0.22f, 0.5f, 0.58f) },
            new Chapter { nameTr = "Kuzey Kayalıkları", introTr = "Büyük gemiler ve uzaktan ateş eden Topçular.\nYeni kart: Yaylım Ateşi.", nameEn = "Northern Cliffs", introEn = "Big ships and long-range Gunboats.\nNew card: Volley.",
                land = new[] { "stone", "stone-rocks", "stone-hill", "grass-forest", "dirt-lumber" },
                sea = new Color(0.15f, 0.31f, 0.47f) },
            new Chapter { nameTr = "Hayalet Denizi", introTr = "Hayalet gemiler ışıktan korkmaz.\nOnları sadece top durdurur.", nameEn = "Ghost Sea", introEn = "Ghost ships fear no light.\nOnly cannons stop them.",
                land = new[] { "stone", "dirt", "stone-rocks", "sand-rocks", "grass-hill" },
                sea = new Color(0.12f, 0.19f, 0.32f) },
        };
    }

    public enum Weather { Clear, Storm, Night }

    public struct LevelDef
    {
        public int number, seed, radius, ruins, pirates, spawnEvery;
        public float ambushChance, bigChance, ghostChance, fastChance, gunnerChance;
        public System.Collections.Generic.List<CardType> deck;
        public bool daily, endless, boss;
        public Weather weather;
        public Chapter chapter;
        public int chapterIndex;

        public const int PerChapter = 15;
        public const int Count = PerChapter * 4;

        public static LevelDef Get(int n)
        {
            var d = new LevelDef { number = n, seed = 1000 + n * 7919 };
            int ch = Mathf.Clamp((n - 1) / PerChapter, 0, 3);
            int k = (n - 1) % PerChapter + 1;   // 1..15 inside the chapter
            d.chapterIndex = ch;
            d.chapter = Chapter.All[ch];

            // difficulty rises inside each chapter, and a bit more per chapter (t: 0 .. ~2)
            float t = (k - 1) / 14f + ch * 0.35f;
            d.radius = n <= 2 ? 3 : n <= 6 ? 4 : t < 1.1f ? 5 : 6;
            d.ruins = n == 1 ? 1 : n <= 4 ? 2 : t < 0.6f ? 3 : t < 1.3f ? 4 : 5;
            d.pirates = n == 1 ? 0 : n <= 3 ? 1 : Mathf.Min(6, 2 + Mathf.FloorToInt(t * 2f));
            d.spawnEvery = n <= 2 ? 0 : n <= 5 ? 3 : t < 0.45f ? 3 : t < 1.45f ? 2 : 1;
            d.ambushChance = n < 5 ? 0f : Mathf.Min(0.1f, 0.03f + t * 0.04f);
            d.fastChance = ch >= 1 ? 0.25f : 0f;
            d.bigChance = ch >= 2 ? 0.22f + 0.08f * (ch - 2) : 0f;
            d.gunnerChance = ch >= 2 ? 0.12f + 0.05f * (ch - 2) : 0f;
            d.ghostChance = ch >= 3 ? 0.18f + k * 0.01f : 0f;
            d.boss = k == PerChapter;
            if (d.boss) d.pirates = Mathf.Max(1, d.pirates - 2);
            else if (n >= 8 && (k == 8 || k == 13)) d.weather = Weather.Storm;
            else if (ch >= 1 && (k == 9 || k == 14 || k == 4)) d.weather = Weather.Night;
            if (d.weather == Weather.Storm)
            {
                d.pirates = Mathf.Min(7, d.pirates + 1);
                d.spawnEvery = d.spawnEvery <= 0 ? 3 : Mathf.Max(1, d.spawnEvery - 1);
            }
            d.deck = StarterDeck(n, ch);
            return d;
        }

        /// The cards you start a level with. Cards cycle (discard pile is reshuffled), so this is
        /// about the MIX, not the amount: new chapters add new tools.
        public static System.Collections.Generic.List<CardType> StarterDeck(int n, int ch)
        {
            var l = new System.Collections.Generic.List<CardType>();
            void Add(CardType c, int x) { for (int i = 0; i < x; i++) l.Add(c); }
            Add(CardType.Scout, 5);
            Add(CardType.Lighthouse, 4);
            if (n >= 2) Add(CardType.Cannon, 3);
            if (n >= 4) Add(CardType.Buoy, 1);
            if (n >= 6) Add(CardType.Logbook, 1);
            if (ch >= 1) { Add(CardType.Wind, 1); Add(CardType.Smoke, 1); Add(CardType.Oil, 1); }
            if (ch >= 2) { Add(CardType.Volley, 1); Add(CardType.Repair, 1); }
            if (ch >= 3) Add(CardType.Cannon, 1);
            return l;
        }

        /// Same puzzle for everyone today, at a mid-late difficulty.
        public static LevelDef Daily(DateTime date)
        {
            int dayNum = (int)(date.Date - new DateTime(2026, 1, 1)).TotalDays;
            var rnd = new System.Random(dayNum * 31337);
            int baseLevel = 20 + rnd.Next(35);
            var d = Get(baseLevel);
            d.seed = 900000 + dayNum;
            d.daily = true;
            return d;
        }

        /// Endless wave: climbs ~3 levels per wave, then keeps adding pressure past the campaign.
        /// The deck is NOT from here: the run keeps its own deck that grows with your picks.
        public static LevelDef Endless(int wave)
        {
            int n = Mathf.Min(LevelDef.Count, 3 + wave * 3);
            var d = Get(n);
            d.seed = UnityEngine.Random.Range(1, int.MaxValue / 2);
            d.endless = true;
            int extra = Mathf.Max(0, 3 + wave * 3 - LevelDef.Count) / 6;
            d.pirates = Mathf.Min(6, d.pirates + extra);
            d.spawnEvery = Mathf.Max(2, d.spawnEvery - extra);
            return d;
        }
    }

    public static class Progress
    {
        public static int Stars(int level) => PlayerPrefs.GetInt("stars_" + level, 0);
        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt("unlocked", 1), 1, LevelDef.Count);
        public static int TotalStars { get { int s = 0; for (int i = 1; i <= LevelDef.Count; i++) s += Stars(i); return s; } }

        public static void Complete(int level, int stars)
        {
            if (stars > Stars(level)) PlayerPrefs.SetInt("stars_" + level, stars);
            if (level + 1 > Unlocked) PlayerPrefs.SetInt("unlocked", Mathf.Min(level + 1, LevelDef.Count));
            PlayerPrefs.Save();
        }

        public static int EndlessBest
        {
            get => PlayerPrefs.GetInt("endlessBest", 0);
            set { PlayerPrefs.SetInt("endlessBest", value); PlayerPrefs.Save(); }
        }

        /// Regions whose 15 levels are all won.
        public static int ChaptersDone
        {
            get
            {
                int c = 0;
                for (int ch = 0; ch < Chapter.All.Length; ch++)
                {
                    bool all = true;
                    for (int k = 1; k <= LevelDef.PerChapter && all; k++) all = Stars(ch * LevelDef.PerChapter + k) > 0;
                    if (all) c++;
                }
                return c;
            }
        }

        public static string TodayKey => DateTime.Now.ToString("yyyyMMdd");
        public static int DailyStars => PlayerPrefs.GetInt("daily_" + TodayKey, 0);
        public static int DailyStreak => PlayerPrefs.GetInt("dailyStreak", 0);

        public static void CompleteDaily(int stars)
        {
            if (DailyStars == 0)
            {
                string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
                int streak = PlayerPrefs.GetString("dailyLast", "") == yesterday ? DailyStreak + 1 : 1;
                PlayerPrefs.SetInt("dailyStreak", streak);
                PlayerPrefs.SetString("dailyLast", TodayKey);
            }
            if (stars > DailyStars) PlayerPrefs.SetInt("daily_" + TodayKey, stars);
            PlayerPrefs.Save();
        }

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt("tut", 0) == 1;
            set => PlayerPrefs.SetInt("tut", value ? 1 : 0);
        }

        public static bool ChapterIntroSeen(int ch) => PlayerPrefs.GetInt("chIntro" + ch, 0) == 1;
        public static void MarkChapterIntro(int ch) => PlayerPrefs.SetInt("chIntro" + ch, 1);
    }
}
