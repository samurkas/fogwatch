using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    /// Main menu: chapter pages of 15 levels, daily challenge, total stars.
    public partial class GameManager
    {
        int menuChapter;
        Text chapterTitle, starTotal, dailyLabel, endlessLabel;
        Button prevCh, nextCh;
        RectTransform chapterPanel, levelGrid;

        void BuildMenu()
        {
            menu = UIKit.Full("Menu", canvas.transform);
            UIKit.Img(menu, null, new Color(0.08f, 0.16f, 0.28f, 0.8f));

            var title = UIKit.Label(menu, "Fogwatch", 160, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter, true);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(1000, 220), new Vector2(0, -250));
            UIKit.Outline(title, new Color(0, 0, 0, 0.45f), 8);
            var sub = UIKit.Label(menu, Loc.T("Fener Adaları", "Lighthouse Tactics"), 48, new Color(0.85f, 0.93f, 1f), TextAnchor.MiddleCenter, true);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(900, 70), new Vector2(0, -405));
            UIKit.Outline(sub, new Color(0, 0, 0, 0.4f), 3);

            starTotal = UIKit.Label(menu, "", 44, Color.white, TextAnchor.MiddleCenter, true);
            UIKit.Place(starTotal.rectTransform, new Vector2(0.5f, 1), new Vector2(900, 70), new Vector2(0, -520));
            UIKit.Outline(starTotal, new Color(0, 0, 0, 0.4f));

            var play = UIKit.Button(menu, Loc.T("Oyna", "Play"), "UI/btn_yellow", () => StartLevel(Progress.Unlocked), 70);
            UIKit.Place((RectTransform)play.transform, new Vector2(0.5f, 1), new Vector2(560, 160), new Vector2(0, -660));

            var daily = UIKit.Button(menu, "", "UI/btn_green", StartDaily, 44);
            UIKit.Place((RectTransform)daily.transform, new Vector2(0.5f, 1), new Vector2(370, 130), new Vector2(-195, -830));
            var endless = UIKit.Button(menu, "", "UI/btn_red", StartEndless, 40);
            UIKit.Place((RectTransform)endless.transform, new Vector2(0.5f, 1), new Vector2(370, 130), new Vector2(195, -830));
            endlessLabel = endless.GetComponentInChildren<Text>();
            endlessLabel.supportRichText = true;
            dailyLabel = daily.GetComponentInChildren<Text>();
            dailyLabel.supportRichText = true;

            // chapter pager
            chapterPanel = UIKit.Rect("Chapter", menu, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
            UIKit.Place(chapterPanel, new Vector2(0.5f, 1), new Vector2(960, 800), new Vector2(0, -1340));
            UIKit.Img(chapterPanel, "UI/panel", new Color(1, 1, 1, 0.14f));

            chapterTitle = UIKit.Label(chapterPanel, "", 50, Color.white, TextAnchor.UpperCenter, true);
            chapterTitle.rectTransform.offsetMax = new Vector2(0, -26);
            UIKit.Outline(chapterTitle, new Color(0, 0, 0, 0.4f));

            prevCh = UIKit.Button(chapterPanel, "<", "UI/sq_blue", () => { menuChapter--; RefreshMenu(); }, 50);
            UIKit.Place((RectTransform)prevCh.transform, new Vector2(0, 1), new Vector2(100, 90), new Vector2(80, -60));
            nextCh = UIKit.Button(chapterPanel, ">", "UI/sq_blue", () => { menuChapter++; RefreshMenu(); }, 50);
            UIKit.Place((RectTransform)nextCh.transform, new Vector2(1, 1), new Vector2(100, 90), new Vector2(-80, -60));

            levelGrid = UIKit.Rect("Levels", chapterPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0));
            UIKit.Place(levelGrid, new Vector2(0.5f, 0), new Vector2(880, 600), new Vector2(0, 340));
            var grid = levelGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(152, 152); grid.spacing = new Vector2(26, 34);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 5;

            // bottom row: settings / achievements
            var set = UIKit.Button(menu, Loc.T("Ayarlar", "Settings"), "UI/btn_blue", () => ShowSettings(false), 38);
            UIKit.Place((RectTransform)set.transform, new Vector2(0.5f, 0), new Vector2(300, 120), new Vector2(-315, 100));

            var shop = UIKit.Button(menu, Loc.T("Atölye", "Workshop"), "UI/btn_green", ShowShop, 38);
            UIKit.Place((RectTransform)shop.transform, new Vector2(0.5f, 0), new Vector2(300, 120), new Vector2(0, 100));

            var ach = UIKit.Button(menu, Loc.T("Başarımlar", "Awards"), "UI/btn_yellow", ShowAchievements, 38);
            UIKit.Place((RectTransform)ach.transform, new Vector2(0.5f, 0), new Vector2(300, 120), new Vector2(315, 100));
        }

        void ShowAchievements()
        {
            var panel = UIKit.Full("Achievements", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.88f));
            var card = UIKit.Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(960, 1720), Vector2.zero);
            UIKit.Img(card, "UI/panel", Color.white);

            var title = UIKit.Label(card, Loc.T($"Başarımlar  {Achievements.Count}/{Achievements.All.Length}",
                $"Awards  {Achievements.Count}/{Achievements.All.Length}"), 60, Ink, TextAnchor.UpperCenter, true);
            title.rectTransform.offsetMax = new Vector2(0, -40);

            var list = UIKit.Rect("List", card, new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 190), new Vector2(-40, -140));
            var v = list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8; v.childControlHeight = true; v.childForceExpandHeight = true; v.childControlWidth = true;
            foreach (var d in Achievements.All)
            {
                bool has = Achievements.Has(d.id);
                var row = UIKit.Rect(d.id, list, Vector2.zero, Vector2.one);
                UIKit.Img(row, "UI/panel", has ? new Color(1f, 0.9f, 0.55f) : new Color(0.85f, 0.88f, 0.92f));
                int prog = Mathf.Min(Achievements.Stat(d.stat), d.goal);
                var l = UIKit.Label(row, $"<b>{(has ? "★" : "☆")} {Achievements.Name(d)}</b>   <size=26>{Achievements.Desc(d)}</size>" +
                    (has ? "" : $"  <size=26><color=#00000088>({prog}/{d.goal})</color></size>"),
                    32, has ? Ink : new Color(0.35f, 0.4f, 0.5f), TextAnchor.MiddleLeft);
                l.supportRichText = true;
                l.rectTransform.offsetMin = new Vector2(24, 0);
            }

            var close = UIKit.Button(card, Loc.T("Kapat", "Close"), "UI/btn_blue", () => Destroy(panel.gameObject), 48);
            UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(420, 120), new Vector2(0, 90));
        }

        void ShowMenu()
        {
            StopAllCoroutines();
            Sfx.Mood(Weather.Clear, false);
            Ads.SetBanner(true);
            StartCoroutine(DailyChest());
            CloseOverlays();
            playing = false; busy = false;
            if (board) board.ClearHighlights();
            hud.gameObject.SetActive(false);
            endPanel.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            menuChapter = Mathf.Clamp((Progress.Unlocked - 1) / LevelDef.PerChapter, 0, Chapter.All.Length - 1);
            RefreshMenu();
            if (!board) StartPreview();
        }

        void RefreshMenu()
        {
            menuChapter = Mathf.Clamp(menuChapter, 0, Chapter.All.Length - 1);
            int unlocked = Progress.Unlocked;
            int first = menuChapter * LevelDef.PerChapter + 1;
            bool chapterOpen = first <= unlocked;

            starTotal.text = $"★ {Progress.TotalStars} / {LevelDef.Count * 3}";
            int ds = Progress.DailyStars;
            dailyLabel.text = ds > 0
                ? Loc.T($"Günlük {new string('★', ds)}\n<size=26>Seri: {Progress.DailyStreak} gün</size>", $"Daily {new string('★', ds)}\n<size=26>Streak: {Progress.DailyStreak} days</size>")
                : Loc.T($"Günlük Görev\n<size=26>Seri: {Progress.DailyStreak} gün</size>", $"Daily\n<size=26>Streak: {Progress.DailyStreak} days</size>");
            endlessLabel.text = Loc.T($"Sonsuz Mod\n<size=26>Rekor: {Progress.EndlessBest}. dalga</size>", $"Endless\n<size=26>Best: wave {Progress.EndlessBest}</size>");
            endlessLabel.fontSize = 40;
            dailyLabel.fontSize = 40;

            var ch = Chapter.All[menuChapter];
            chapterTitle.text = chapterOpen ? $"{menuChapter + 1}. {ch.name}" : $"{menuChapter + 1}. ???";
            prevCh.gameObject.SetActive(menuChapter > 0);
            nextCh.gameObject.SetActive(menuChapter < Chapter.All.Length - 1);

            foreach (Transform c in levelGrid) Destroy(c.gameObject);
            for (int i = first; i < first + LevelDef.PerChapter; i++)
            {
                int n = i;
                bool open = n <= unlocked;
                int s = Progress.Stars(n);
                var b = UIKit.Button(levelGrid, n.ToString(), open ? (s > 0 ? "UI/sq_green" : "UI/sq_blue") : "UI/sq_grey",
                    () => { if (open) StartLevel(n); else Sfx.Error(); }, 54);
                if (!open)
                {
                    var lt = b.GetComponentInChildren<Text>();
                    lt.color = new Color(0.55f, 0.6f, 0.68f);
                    lt.GetComponent<Shadow>().enabled = false;
                    b.GetComponent<Image>().color = new Color(1, 1, 1, 0.55f);
                }
                var ld = LevelDef.Get(n);
                string tag = ld.boss ? "BOSS" : ld.weather == Weather.Storm ? Loc.T("Fırtına", "Storm") : ld.weather == Weather.Night ? Loc.T("Gece", "Night") : null;
                if (tag != null)
                {
                    var tg = UIKit.Rect("Tag", (RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                    UIKit.Place(tg, new Vector2(0.5f, 1), new Vector2(ld.boss ? 100 : 124, 40), new Vector2(0, 8));
                    UIKit.Img(tg, "UI/panel", ld.boss ? new Color(0.62f, 0.3f, 0.75f) : ld.weather == Weather.Night ? new Color(0.2f, 0.25f, 0.5f) : new Color(0.4f, 0.47f, 0.55f));
                    UIKit.Label(tg, tag, 24, Color.white, TextAnchor.MiddleCenter, true);
                }
                if (s > 0)
                {
                    var st = UIKit.Label(b.transform, new string('★', s), 28, new Color(1f, 0.85f, 0.3f), TextAnchor.LowerCenter, true);
                    st.rectTransform.offsetMin = new Vector2(0, -36);
                    UIKit.Outline(st, new Color(0, 0, 0, 0.5f), 2);
                }
            }
        }

        void StartPreview()
        {
            level = LevelDef.Get(5);
            var root = new GameObject("Board");
            board = root.AddComponent<Board>();
            fleet = root.AddComponent<PirateFleet>();
            board.Build(level);
            fleet.Init(board);
            FrameCamera();
        }

        // ---------- chapter intro ----------

        IEnumerator ChapterIntro(LevelDef def)
        {
            Progress.MarkChapterIntro(def.chapterIndex);
            var panel = UIKit.Full("ChapterIntro", canvas.transform);
            var bg = UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.85f));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            var t1 = UIKit.Label(panel, Loc.T($"Bölge {def.chapterIndex + 1}", $"Region {def.chapterIndex + 1}"), 50, new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter, true);
            UIKit.Place(t1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000, 80), new Vector2(0, 200));
            var t2 = UIKit.Label(panel, def.chapter.name, 100, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter, true);
            UIKit.Place(t2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000, 140), new Vector2(0, 90));
            UIKit.Outline(t2, new Color(0, 0, 0, 0.5f), 6);
            var t3 = UIKit.Label(panel, def.chapter.intro, 44, Color.white, TextAnchor.UpperCenter);
            UIKit.Place(t3.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900, 200), new Vector2(0, -60));
            var go = UIKit.Button(panel, Loc.T("Yola Çık", "Set Sail"), "UI/btn_yellow", () => Destroy(panel.gameObject), 56);
            UIKit.Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(480, 140), new Vector2(0, -300));
            Sfx.Bell();
            for (float e = 0; e < 0.4f && group; e += Time.deltaTime) { group.alpha = e / 0.4f; yield return null; }
            if (group) group.alpha = 1;
            while (panel) yield return null;   // wait for "Set Sail"
        }

    }
}
