using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    /// Permanent upgrades bought with earned stars. Stars spent are tracked separately,
    /// so star progress (and level unlocks) never goes down.
    public static class Upgrades
    {
        public class Def
        {
            public string id, tr, en, descTr, descEn;
            public int[] cost;   // one entry per level
        }

        public static readonly Def[] All =
        {
            new() { id = "hull",   tr = "Sağlam Liman",  en = "Sturdy Port",   cost = new[] { 10, 30 }, descTr = "Limana +1 can.",                       descEn = "+1 port health." },
            new() { id = "cannon", tr = "Cephanelik",    en = "Armory",        cost = new[] { 6, 18 },  descTr = "Başlangıç destene +1 Top Atışı.",      descEn = "+1 Cannon in your starting deck." },
            new() { id = "oil",    tr = "Yağ Deposu",    en = "Oil Store",     cost = new[] { 15 },     descTr = "Her bölümün ilk turunda +1 Yağ.",      descEn = "+1 Oil on the first turn of each level." },
            new() { id = "repair", tr = "Tamir Ustası",  en = "Shipwright",    cost = new[] { 12 },     descTr = "Destene bir Onarım kartı eklenir.",    descEn = "Adds a Repair card to your deck." },
            new() { id = "hand",   tr = "Geniş Masa",    en = "Big Table",     cost = new[] { 40 },     descTr = "Her tur 1 kart fazla çek (6 kart).",   descEn = "Draw 1 extra card each turn (6 cards)." },
        };

        public static int Level(string id) => GameManager.AutoRunning ? 0 : PlayerPrefs.GetInt("up_" + id, 0);
        public static int Spent => PlayerPrefs.GetInt("up_spent", 0);
        public static int Bonus => PlayerPrefs.GetInt("up_bonus", 0);
        public static int Wallet => Progress.TotalStars + Bonus - Spent;

        public static string Name(Def d) => Loc.EN ? d.en : d.tr;
        public static string Desc(Def d) => Loc.EN ? d.descEn : d.descTr;

        public static bool TryBuy(Def d)
        {
            int lv = Level(d.id);
            if (lv >= d.cost.Length || Wallet < d.cost[lv]) return false;
            PlayerPrefs.SetInt("up_spent", Spent + d.cost[lv]);
            PlayerPrefs.SetInt("up_" + d.id, lv + 1);
            PlayerPrefs.Save();
            return true;
        }

        /// Adds upgrade cards to a level's starting deck.
        public static void ApplyToDeck(System.Collections.Generic.List<CardType> deck)
        {
            for (int i = 0; i < Level("cannon"); i++) deck.Add(CardType.Cannon);
            if (Level("repair") > 0) deck.Add(CardType.Repair);
        }
    }

    /// Captains: pick one before playing. Each bends a rule; later ones trade a downside for a big upside.
    public static class Captains
    {
        public class Def { public string tr, en, powTr, powEn; public int unlockAfter; }

        public static readonly Def[] All =
        {
            new() { tr = "Bekçi Ada",          en = "Keeper Ada",        unlockAfter = 0,  powTr = "Dengeli. Özel güç yok.",                              powEn = "Balanced. No special power." },
            new() { tr = "Topçu Demir",        en = "Gunner Demir",      unlockAfter = 10, powTr = "Toplar 3 kare uzağa atar (normalde 2).",              powEn = "Cannons reach 3 tiles (normally 2)." },
            new() { tr = "Kâşif Mira",         en = "Explorer Mira",     unlockAfter = 20, powTr = "Gözcü 2 halka açar. Ama liman 1 can eksik.",           powEn = "Scout opens 2 rings. But the port has 1 less health." },
            new() { tr = "Tüccar Selim",       en = "Merchant Selim",    unlockAfter = 35, powTr = "Her tur +1 Yağ. Ama elin 4 kart.",                    powEn = "+1 Oil every turn. But your hand is 4 cards." },
        };

        public static int Current
        {
            get { if (GameManager.AutoRunning) return 0; int c = PlayerPrefs.GetInt("captain", 0); return Unlocked(c) ? c : 0; }
            set => PlayerPrefs.SetInt("captain", value);
        }
        public static bool Unlocked(int i) => i == 0 || Progress.Unlocked > All[i].unlockAfter;
        public static string Name(int i) => Loc.EN ? All[i].en : All[i].tr;
        public static string Power(int i) => Loc.EN ? All[i].powEn : All[i].powTr;

        public static int CannonRange => Current == 1 ? 3 : 2;
        public static int ScoutRadius => Current == 2 ? 2 : 1;
        public static int HpMod => Current == 2 ? -1 : 0;
        public static int OilMod => Current == 3 ? 1 : 0;
        public static int HandMod => Current == 3 ? -1 : 0;
    }

    /// Daily login chest: a small star gift, growing over a 7-day streak.
    public static class LoginChest
    {
        static readonly int[] Rewards = { 1, 1, 2, 2, 3, 3, 5 };
        static string Today => System.DateTime.Now.ToString("yyyyMMdd");
        static string Yesterday => System.DateTime.Now.AddDays(-1).ToString("yyyyMMdd");

        public static bool Ready => PlayerPrefs.GetString("chest_last", "") != Today;

        /// Day of the streak the next claim lands on (1..7).
        public static int NextDay
        {
            get
            {
                int streak = PlayerPrefs.GetString("chest_last", "") == Yesterday ? PlayerPrefs.GetInt("chest_streak", 0) : 0;
                return streak % Rewards.Length + 1;
            }
        }

        public static int Claim()
        {
            int day = NextDay, r = Rewards[day - 1];
            PlayerPrefs.SetInt("chest_streak", day);
            PlayerPrefs.SetString("chest_last", Today);
            PlayerPrefs.SetInt("up_bonus", Upgrades.Bonus + r);
            PlayerPrefs.Save();
            return r;
        }

        public static string Row(int claimedDay)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i <= Rewards.Length; i++)
                sb.Append(i <= claimedDay ? $"<color=#e0a000>★{Rewards[i - 1]}</color>  " : $"<color=#00000055>★{Rewards[i - 1]}</color>  ");
            return sb.ToString();
        }
    }

    public partial class GameManager
    {
        IEnumerator DailyChest()
        {
            yield return new WaitForSeconds(0.6f);
            if (!LoginChest.Ready || !Progress.ChapterIntroSeen(0)) yield break;   // not on the very first launch
            int day = LoginChest.NextDay;
            int r = LoginChest.Claim();
            Sfx.Confirm(); Haptics.Buzz();
            yield return Popup(Loc.T($"Günlük Sandık · {day}. gün", $"Daily Chest · Day {day}"),
                Loc.T($"<size=64><color=#e0a000>+{r} ★</color></size>\nAtölye'de harcayabilirsin!\n\n", $"<size=64><color=#e0a000>+{r} ★</color></size>\nSpend it in the Workshop!\n\n") +
                LoginChest.Row(day) + Loc.T("\n<size=26>Her gün gel, ödül büyüsün. Bir gün kaçırırsan seri sıfırlanır.</size>", "\n<size=26>Come back daily for bigger rewards. Miss a day and the streak resets.</size>"));
        }

        void ShowShop()
        {
            var panel = UIKit.Full("Shop", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.88f));
            var card = UIKit.Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(960, 1700), Vector2.zero);
            UIKit.Img(card, "UI/panel", Color.white);

            var title = UIKit.Label(card, Loc.T("Fener Atölyesi", "Lighthouse Workshop"), 60, Ink, TextAnchor.UpperCenter, true);
            title.rectTransform.offsetMax = new Vector2(0, -40);
            var wallet = UIKit.Label(card, "", 44, new Color(0.85f, 0.6f, 0.05f), TextAnchor.UpperCenter, true);
            wallet.rectTransform.offsetMax = new Vector2(0, -125);
            var hint = UIKit.Label(card, Loc.T("Yıldızlarını kalıcı güçlendirmelere harca.\nHarcamak ilerlemeni azaltmaz.", "Spend stars on permanent upgrades.\nSpending never lowers your progress."), 28, new Color(0.4f, 0.45f, 0.55f), TextAnchor.UpperCenter);
            hint.rectTransform.offsetMax = new Vector2(0, -190);

            // captain picker
            var capRow = UIKit.Rect("Captain", card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -510), new Vector2(-40, -290));
            UIKit.Img(capRow, "UI/panel", new Color(1f, 0.93f, 0.7f));
            var capText = UIKit.Label(capRow, "", 34, Ink, TextAnchor.MiddleLeft);
            capText.supportRichText = true;
            capText.rectTransform.offsetMin = new Vector2(24, 0); capText.rectTransform.offsetMax = new Vector2(-250, 0);
            void ShowCap()
            {
                int c = Captains.Current;
                capText.text = $"<size=26>{Loc.T("KAPTAN", "CAPTAIN")}</size>\n<b>{Captains.Name(c)}</b>\n<size=27>{Captains.Power(c)}</size>";
                for (int i = 1; i < Captains.All.Length; i++)
                    if (!Captains.Unlocked(i))
                    {
                        capText.text += Loc.T($"\n<size=23><color=#00000080>{Captains.Name(i)}: {Captains.All[i].unlockAfter}. bölümden sonra</color></size>",
                                              $"\n<size=23><color=#00000080>{Captains.Name(i)}: after level {Captains.All[i].unlockAfter}</color></size>");
                        break;
                    }
            }
            var capBtn = UIKit.Button(capRow, Loc.T("Değiştir", "Change"), "UI/btn_blue", () =>
            {
                int c = Captains.Current;
                for (int i = 1; i <= Captains.All.Length; i++)
                {
                    int n = (c + i) % Captains.All.Length;
                    if (Captains.Unlocked(n)) { Captains.Current = n; break; }
                    Toast(Loc.T($"{Captains.Name(n)}: {Captains.All[n].unlockAfter}. bölümden sonra açılır", $"{Captains.Name(n)}: unlocks after level {Captains.All[n].unlockAfter}"));
                }
                Sfx.Click(); ShowCap();
            }, 36);
            UIKit.Place((RectTransform)capBtn.transform, new Vector2(1, 0.5f), new Vector2(210, 110), new Vector2(-125, 0));
            ShowCap();

            var list = UIKit.Rect("List", card, Vector2.zero, Vector2.one, new Vector2(40, 200), new Vector2(-40, -530));
            var v = list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 14; v.childControlHeight = true; v.childForceExpandHeight = true; v.childControlWidth = true;

            void Build()
            {
                wallet.text = $"★ {Upgrades.Wallet}";
                for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
                foreach (var d in Upgrades.All)
                {
                    int lv = Upgrades.Level(d.id);
                    bool maxed = lv >= d.cost.Length;
                    var row = UIKit.Rect(d.id, list, Vector2.zero, Vector2.one);
                    UIKit.Img(row, "UI/panel", maxed ? new Color(0.75f, 0.95f, 0.8f) : new Color(0.9f, 0.92f, 0.96f));
                    string pips = new string('●', lv) + new string('○', d.cost.Length - lv);
                    var l = UIKit.Label(row, $"<b>{Upgrades.Name(d)}</b>  <color=#2a9d5c>{pips}</color>\n<size=28>{Upgrades.Desc(d)}</size>", 36, Ink, TextAnchor.MiddleLeft);
                    l.supportRichText = true;
                    l.rectTransform.offsetMin = new Vector2(24, 0); l.rectTransform.offsetMax = new Vector2(-250, 0);
                    var def = d;
                    bool afford = !maxed && Upgrades.Wallet >= d.cost[lv];
                    var b = UIKit.Button(row, maxed ? Loc.T("TAMAM", "MAX") : $"★ {d.cost[lv]}",
                        maxed ? "UI/btn_green" : afford ? "UI/btn_yellow" : "UI/btn_grey", () =>
                        {
                            if (Upgrades.TryBuy(def)) { Sfx.Confirm(); Haptics.Buzz(); Build(); }
                            else Sfx.Error();
                        }, 40);
                    UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(210, 110), new Vector2(-125, 0));
                }
            }
            Build();

            var close = UIKit.Button(card, Loc.T("Kapat", "Close"), "UI/btn_blue", () => { Destroy(panel.gameObject); RefreshMenu(); }, 48);
            UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(420, 120), new Vector2(0, 90));
        }
    }
}
