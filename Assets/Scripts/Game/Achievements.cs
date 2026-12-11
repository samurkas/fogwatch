using System;
using UnityEngine;

namespace Fener
{
    /// Local achievements. The game only reports events (Add / Set); this class decides what unlocks.
    /// Later each id can be mirrored to Google Play Games with the same name.
    public static class Achievements
    {
        public class Def
        {
            public string id, stat, tr, en, descTr, descEn;
            public int goal;
        }

        public static readonly Def[] All =
        {
            new() { id = "first_win",  stat = "wins",      goal = 1,   tr = "İlk Işık",        en = "First Light",       descTr = "İlk bölümü kazan.",               descEn = "Win your first level." },
            new() { id = "wins_25",    stat = "wins",      goal = 25,  tr = "Deneyimli Bekçi", en = "Seasoned Keeper",   descTr = "25 bölüm kazan.",                 descEn = "Win 25 levels." },
            new() { id = "flawless_10",stat = "flawless",  goal = 10,  tr = "Kusursuz Kaptan", en = "Flawless Captain",  descTr = "10 bölümü hiç hasar almadan bitir.", descEn = "Finish 10 levels without damage." },
            new() { id = "sink_10",    stat = "sunk",      goal = 10,  tr = "Topçu",           en = "Gunner",            descTr = "10 korsan gemisi batır.",         descEn = "Sink 10 pirate ships." },
            new() { id = "sink_100",   stat = "sunk",      goal = 100, tr = "Korsan Avcısı",   en = "Pirate Hunter",     descTr = "100 korsan gemisi batır.",        descEn = "Sink 100 pirate ships." },
            new() { id = "light_sink", stat = "lightSunk", goal = 5,   tr = "Kör Edici Işık",  en = "Blinding Beam",     descTr = "Fener ışığıyla 5 gemi batır.",    descEn = "Sink 5 ships with lighthouse light." },
            new() { id = "treasure_20",stat = "treasure",  goal = 20,  tr = "Hazine Avcısı",   en = "Treasure Hunter",   descTr = "20 hazine bul.",                  descEn = "Find 20 treasures." },
            new() { id = "ruins_50",   stat = "ruins",     goal = 50,  tr = "Fenerlerin Efendisi", en = "Lord of Lights", descTr = "50 kayıp feneri yak.",           descEn = "Light 50 lost lighthouses." },
            new() { id = "chapter_1",  stat = "chapters",  goal = 1,   tr = "Kaşif",           en = "Explorer",          descTr = "Bir bölgeyi tamamla.",            descEn = "Complete a region." },
            new() { id = "chapter_4",  stat = "chapters",  goal = 4,   tr = "Denizlerin Hakimi", en = "Ruler of the Seas", descTr = "Bütün bölgeleri tamamla.",      descEn = "Complete every region." },
            new() { id = "stars_90",   stat = "stars",     goal = 90,  tr = "Yıldız Toplayıcı", en = "Star Collector",   descTr = "90 yıldız topla.",                descEn = "Collect 90 stars." },
            new() { id = "stars_180",  stat = "stars",     goal = 180, tr = "Gökyüzü Haritası", en = "Sky Chart",        descTr = "Bütün yıldızları topla.",         descEn = "Collect every star." },
            new() { id = "daily_3",    stat = "streak",    goal = 3,   tr = "Sadık Bekçi",     en = "Loyal Keeper",      descTr = "3 gün üst üste günlük görev.",    descEn = "3-day daily streak." },
            new() { id = "daily_7",    stat = "streak",    goal = 7,   tr = "Haftanın Feneri", en = "Lighthouse of the Week", descTr = "7 gün üst üste günlük görev.", descEn = "7-day daily streak." },
            new() { id = "kraken_1",   stat = "kraken",    goal = 1,   tr = "Canavar Avcısı",  en = "Monster Hunter",    descTr = "Bir Kraken batır.",               descEn = "Sink a Kraken." },
            new() { id = "kraken_4",   stat = "kraken",    goal = 4,   tr = "Derinlerin Efendisi", en = "Lord of the Deep", descTr = "4 Kraken batır.",             descEn = "Sink 4 Krakens." },
            new() { id = "endless_10", stat = "endless",   goal = 10,  tr = "Sonsuz Gece",     en = "Endless Night",     descTr = "Sonsuz modda 10. dalgaya ulaş.",  descEn = "Reach wave 10 in Endless." },
        };

        /// Fired once when an achievement unlocks (UI shows a banner).
        public static event Action<Def> Unlocked;

        public static int Stat(string s) => PlayerPrefs.GetInt("st_" + s, 0);
        public static bool Has(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;
        public static int Count { get { int c = 0; foreach (var d in All) if (Has(d.id)) c++; return c; } }

        /// Counters that only grow (ships sunk, treasures...).
        public static void Add(string stat, int n = 1)
        {
            if (n <= 0 || GameManager.AutoRunning) return;
            PlayerPrefs.SetInt("st_" + stat, Stat(stat) + n);
            Check(stat);
        }

        /// Values that are measured (total stars, best wave...): keeps the maximum.
        public static void Set(string stat, int value)
        {
            if (GameManager.AutoRunning || value <= Stat(stat)) return;
            PlayerPrefs.SetInt("st_" + stat, value);
            Check(stat);
        }

        static void Check(string stat)
        {
            int v = Stat(stat);
            foreach (var d in All)
            {
                if (d.stat != stat || Has(d.id) || v < d.goal) continue;
                PlayerPrefs.SetInt("ach_" + d.id, 1);
                Unlocked?.Invoke(d);
            }
            PlayerPrefs.Save();
        }

        public static string Name(Def d) => Loc.T(d.tr, d.en);
        public static string Desc(Def d) => Loc.T(d.descTr, d.descEn);
    }
}
