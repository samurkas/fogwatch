using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    public partial class GameManager
    {
        // ============================ HUD ============================

        public static readonly Color Ink = new(0.12f, 0.18f, 0.3f);

        Canvas canvas;
        RectTransform hud, menu, endPanel, handBar, detail, oilBox, threatChip, spawnChip, endTurnRt;
        Text levelText, hpText, ruinText, threatText, spawnText, oilText, deckText, toastText;
        Text detailTitle, detailBody, endTitle, endBody;
        Button detailPlay, endNext, endTurnBtn;
        Text endTurnLabel; Image tideFill;
        Image threatBg;
        CanvasGroup toastGroup;
        Image[] endStars, oilDrops;
        readonly List<Button> cardButtons = new();
        Coroutine toastCo;
        int freshFrom = int.MaxValue;   // cards at index >= this slide in from the deck

        public RectTransform HudRoot => hud;
        public RectTransform OilBox => oilBox;
        public RectTransform EndTurnButton => endTurnRt;
        public RectTransform ThreatChip => threatChip;
        public RectTransform CardRect(CardType c)
        {
            int i = hand.IndexOf(c);
            return i >= 0 && i < cardButtons.Count ? (RectTransform)cardButtons[i].transform : null;
        }

        void BuildHud()
        {
            hud = UIKit.Full("HUD", canvas.transform);

            // ---- top bar ----
            var top = UIKit.Rect("Top", hud, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -175), new Vector2(-20, -35));
            UIKit.Img(top, "UI/panel", new Color(1, 1, 1, 0.95f));
            var pause = UIKit.Button(top, "II", "UI/sq_blue", () => ShowSettings(true), 46);
            UIKit.Place((RectTransform)pause.transform, new Vector2(0, 0.5f), new Vector2(110, 110), new Vector2(75, 0));
            levelText = UIKit.Label(top, "", 44, Ink, TextAnchor.MiddleLeft, true);
            levelText.rectTransform.offsetMin = new Vector2(150, 0);
            hpText = UIKit.Label(top, "", 48, new Color(0.85f, 0.2f, 0.25f), TextAnchor.MiddleCenter, true);
            hpText.supportRichText = true;
            hpText.rectTransform.offsetMin = new Vector2(120, 0);
            ruinText = UIKit.Label(top, "", 40, Ink, TextAnchor.MiddleRight, true);
            ruinText.rectTransform.offsetMax = new Vector2(-30, 0);

            // ---- info chips: threat (damage next pirate turn) and next reinforcement ----
            threatChip = UIKit.Rect("Threat", hud, new Vector2(0, 1), new Vector2(0, 1));
            UIKit.Place(threatChip, new Vector2(0, 1), new Vector2(470, 74), new Vector2(255, -225));
            threatBg = UIKit.Img(threatChip, "UI/panel", Color.white);
            threatText = UIKit.Label(threatChip, "", 34, Color.white, TextAnchor.MiddleCenter, true);
            UIKit.Outline(threatText, new Color(0, 0, 0, 0.35f), 2);

            spawnChip = UIKit.Rect("Spawn", hud, new Vector2(1, 1), new Vector2(1, 1));
            UIKit.Place(spawnChip, new Vector2(1, 1), new Vector2(470, 74), new Vector2(-255, -225));
            UIKit.Img(spawnChip, "UI/panel", new Color(0.1f, 0.15f, 0.25f, 0.8f));
            spawnText = UIKit.Label(spawnChip, "", 32, Color.white, TextAnchor.MiddleCenter, true);

            // ---- toast ----
            var toast = UIKit.Rect("Toast", hud, new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -395), new Vector2(-50, -275));
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            UIKit.Img(toast, "UI/panel", new Color(0.1f, 0.15f, 0.25f, 0.9f));
            toastText = UIKit.Label(toast, "", 36, Color.white, TextAnchor.MiddleCenter, true);
            toastText.rectTransform.offsetMin = new Vector2(24, 0); toastText.rectTransform.offsetMax = new Vector2(-24, 0);
            toastText.resizeTextForBestFit = true; toastText.resizeTextMinSize = 24; toastText.resizeTextMaxSize = 36;
            toastText.verticalOverflow = VerticalWrapMode.Truncate;
            toastGroup.alpha = 0; toastGroup.blocksRaycasts = false;

            // ---- hand ----
            handBar = UIKit.Rect("Hand", hud, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 24), new Vector2(-14, 344));

            // ---- action row: oil / deck / end turn ----
            oilBox = UIKit.Rect("Oil", hud, new Vector2(0, 0), new Vector2(0, 0));
            UIKit.Place(oilBox, new Vector2(0, 0), new Vector2(400, 120), new Vector2(220, 425));
            UIKit.Img(oilBox, "UI/panel", new Color(0.1f, 0.15f, 0.25f, 0.88f));
            oilText = UIKit.Label(oilBox, "", 34, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperCenter, true);
            oilText.rectTransform.offsetMax = new Vector2(0, -8);
            oilDrops = new Image[OilCap + 3];
            for (int i = 0; i < oilDrops.Length; i++)
            {
                var d = UIKit.Rect("Drop", oilBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0));
                UIKit.Place(d, new Vector2(0.5f, 0), new Vector2(38, 38), new Vector2((i - (oilDrops.Length - 1) / 2f) * 42, 34));
                oilDrops[i] = UIKit.Img(d, "UI/sq_yellow", Color.white);
            }

            // zoom controls: pinch works too, but buttons make it discoverable
            (string t, System.Action a)[] zb = { ("+", () => ZoomBy(0.8f)), ("−", () => ZoomBy(1.25f)), ("◎", ResetCameraView) };
            for (int i = 0; i < zb.Length; i++)
            {
                var zbtn = UIKit.Button(hud, zb[i].t, "UI/sq_blue", zb[i].a, 54);
                UIKit.Place((RectTransform)zbtn.transform, new Vector2(1, 0), new Vector2(96, 96), new Vector2(-66, 820 - i * 110));
                var cg = zbtn.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.85f;
            }

            var deckBtn = UIKit.Button(hud, "", "UI/sq_grey", ShowDeckInfo, 28);
            var deckRt = (RectTransform)deckBtn.transform;
            deckRt.anchorMin = deckRt.anchorMax = new Vector2(0.5f, 0);
            deckRt.sizeDelta = new Vector2(170, 110); deckRt.anchoredPosition = new Vector2(10, 425);
            deckText = deckBtn.GetComponentInChildren<Text>();
            deckText.color = Ink; deckText.GetComponent<Shadow>().enabled = false;
            deckText.lineSpacing = 0.9f;

            endTurnBtn = UIKit.Button(hud, Realtime ? "" : Loc.T("Turu Bitir", "End Turn"), "UI/btn_yellow", Hurry, 36);
            endTurnRt = (RectTransform)endTurnBtn.transform;
            UIKit.Place(endTurnRt, new Vector2(1, 0), new Vector2(340, 130), new Vector2(-190, 425));
            endTurnLabel = endTurnBtn.GetComponentInChildren<Text>();
            // countdown bar along the bottom of the button: how long until the pirates move
            var bar = UIKit.Rect("TideBar", endTurnRt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 14), new Vector2(-18, 30));
            UIKit.Img(bar, null, new Color(0, 0, 0, 0.25f));
            var fillRt = UIKit.Rect("Fill", bar, Vector2.zero, Vector2.one);
            tideFill = UIKit.Img(fillRt, null, new Color(0.85f, 0.25f, 0.2f));
            tideFill.type = Image.Type.Filled; tideFill.fillMethod = Image.FillMethod.Horizontal;
            tideFill.sprite = Resources.Load<Sprite>("UI/panel");
            bar.gameObject.SetActive(Realtime);

            // ---- detail panel (selected card / tapped tile) ----
            detail = UIKit.Rect("Detail", hud, new Vector2(0, 0), new Vector2(1, 0), new Vector2(24, 500), new Vector2(-24, 760));
            UIKit.Img(detail, "UI/panel", new Color(1, 1, 1, 0.97f));
            detailTitle = UIKit.Label(detail, "", 42, Ink, TextAnchor.UpperLeft, true);
            detailTitle.supportRichText = true;
            detailTitle.rectTransform.offsetMin = new Vector2(34, 0); detailTitle.rectTransform.offsetMax = new Vector2(-34, -22);
            detailBody = UIKit.Label(detail, "", 32, Ink, TextAnchor.UpperLeft);
            detailBody.supportRichText = true;
            detailBody.rectTransform.offsetMin = new Vector2(34, 20); detailBody.rectTransform.offsetMax = new Vector2(-34, -82);
            detailBody.resizeTextForBestFit = true; detailBody.resizeTextMinSize = 22; detailBody.resizeTextMaxSize = 32;
            detailBody.verticalOverflow = VerticalWrapMode.Truncate;
            detailPlay = UIKit.Button(detail, Loc.T("Oyna", "Play"), "UI/btn_green", PlaySelectedNoTarget, 44);
            UIKit.Place((RectTransform)detailPlay.transform, new Vector2(1, 0), new Vector2(240, 100), new Vector2(-145, 70));
            detail.gameObject.SetActive(false);
        }

        void RefreshUI()
        {
            if (!board) return;
            levelText.text = level.endless ? Loc.T($"Dalga {endlessWave}", $"Wave {endlessWave}")
                : level.daily ? Loc.T("Günlük", "Daily") : Loc.T($"Bölüm {level.number}", $"Level {level.number}");
            hpText.text = new string('♥', portHp) + "<color=#00000030>" + new string('♥', Mathf.Max(0, MaxHp - portHp)) + "</color>";
            ruinText.text = Loc.T($"Fener {LitRuins}/{board.ruins.Count}", $"Lights {LitRuins}/{board.ruins.Count}");

            int threat = fleet.Threat();
            threatText.text = threat > 0 ? Loc.T($"Tehdit: -{threat} ♥", $"Threat: -{threat} ♥") : Loc.T("Liman güvende", "Port is safe");
            threatBg.color = threat > 0 ? new Color(0.9f, 0.3f, 0.3f, 0.95f) : new Color(0.25f, 0.65f, 0.45f, 0.9f);

            int ts = TurnsToSpawn;
            spawnChip.gameObject.SetActive(ts > 0);
            spawnText.text = Realtime
                ? (ts == 1 ? Loc.T("Yeni korsan: sonraki hamle!", "New pirate: next move!") : Loc.T($"Yeni korsan: {ts} hamle", $"New pirate: {ts} moves"))
                : (ts == 1 ? Loc.T("Yeni korsan: bu tur!", "New pirate: this turn!") : Loc.T($"Yeni korsan: {ts} tur", $"New pirate: {ts} turns"));

            int cap = Realtime ? OilMax : MaxOil;
            oilText.text = Loc.T($"YAĞ  {oil}/{cap}", $"OIL  {oil}/{cap}");
            int shown = Mathf.Min(oilDrops.Length, Mathf.Max(oil, cap));
            for (int i = 0; i < oilDrops.Length; i++)
            {
                oilDrops[i].gameObject.SetActive(i < shown);
                oilDrops[i].color = i < oil ? Color.white : new Color(0.4f, 0.4f, 0.45f, 0.6f);
                ((RectTransform)oilDrops[i].transform).anchoredPosition = new Vector2((i - (shown - 1) / 2f) * 42, 34);
            }
            deckText.supportRichText = true;
            deckText.text = Loc.T($"Deste {drawPile.Count}\n<size=24>Atık {discard.Count}</size>", $"Deck {drawPile.Count}\n<size=24>Discard {discard.Count}</size>");
            endTurnBtn.interactable = playing && !busy;
            bool nothing = playing && !busy && !hand.Any(CanPlayNow);
            endTurnBtn.GetComponent<PressScale>().SetBase(nothing ? 1.08f : 1f);

            BuildHand();
        }

        void BuildHand()
        {
            foreach (var b in cardButtons) Destroy(b.gameObject);
            cardButtons.Clear();
            int n = hand.Count;
            float slot = 1f / Mathf.Max(n, 5);
            float start = 0.5f - slot * n / 2f;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var def = Cards.Def(hand[i]);
                bool afford = oil >= def.cost;
                var b = UIKit.Button(handBar, "", "UI/panel", () => SelectCard(idx));
                var img = b.GetComponent<Image>();
                img.color = def.tint;
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2(start + slot * i, 0); rt.anchorMax = new Vector2(start + slot * (i + 1), 1);
                float lift = i == selected ? 42 : 0;
                rt.offsetMin = new Vector2(6, lift); rt.offsetMax = new Vector2(-6, lift);

                // name
                var name = b.GetComponentInChildren<Text>();
                name.text = def.Name; name.color = Ink; name.GetComponent<Shadow>().enabled = false;
                name.alignment = TextAnchor.UpperCenter;
                name.rectTransform.offsetMin = new Vector2(12, 150); name.rectTransform.offsetMax = new Vector2(-12, -86);
                name.resizeTextForBestFit = true; name.resizeTextMinSize = 24; name.resizeTextMaxSize = 40;
                name.verticalOverflow = VerticalWrapMode.Truncate;

                // short effect in the lower half
                var sh = UIKit.Label(b.transform, def.Short, 30, new Color(1, 1, 1, 0.98f), TextAnchor.MiddleCenter, true);
                sh.rectTransform.offsetMin = new Vector2(12, 26); sh.rectTransform.offsetMax = new Vector2(-12, -175);
                sh.resizeTextForBestFit = true; sh.resizeTextMinSize = 20; sh.resizeTextMaxSize = 30;
                sh.verticalOverflow = VerticalWrapMode.Truncate;
                UIKit.Outline(sh, new Color(0, 0, 0, 0.45f), 2);

                // cost badge
                var badge = UIKit.Rect("Cost", b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                UIKit.Place(badge, new Vector2(0.5f, 1), new Vector2(74, 74), new Vector2(0, -46));
                UIKit.Img(badge, "UI/sq_yellow", afford ? Color.white : new Color(0.7f, 0.5f, 0.5f));
                var cost = UIKit.Label(badge, def.cost.ToString(), 46, Color.white, TextAnchor.MiddleCenter, true);
                cost.rectTransform.offsetMin = new Vector2(0, 6);
                UIKit.Outline(cost, new Color(0, 0, 0, 0.45f), 2);

                if (!afford) b.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                if (i == selected) b.GetComponent<PressScale>().SetBase(1.06f);
                cardButtons.Add(b);

                if (i >= freshFrom && !AutoRunning)
                    StartCoroutine(DealIn(rt, (i - freshFrom) * 0.07f));
            }
            freshFrom = int.MaxValue;
        }

        IEnumerator DealIn(RectTransform rt, float delay)
        {
            var group = rt.gameObject.GetComponent<CanvasGroup>();
            if (!group) group = rt.gameObject.AddComponent<CanvasGroup>();
            float targetAlpha = group.alpha;
            group.alpha = 0;
            Vector2 min = rt.offsetMin, max = rt.offsetMax, off = new Vector2(700, -60);
            yield return new WaitForSeconds(delay);
            if (rt && delay < 0.01f) Sfx.Play("Audio/UI/switch_003", 0.35f);
            for (float e = 0; e < 0.28f && rt; e += Time.deltaTime)
            {
                float k = 1 - Mathf.Pow(1 - e / 0.28f, 3);
                rt.offsetMin = min + off * (1 - k); rt.offsetMax = max + off * (1 - k);
                group.alpha = targetAlpha * k;
                yield return null;
            }
            if (!rt) yield break;
            rt.offsetMin = min; rt.offsetMax = max; group.alpha = targetAlpha;
        }

        // ---------- detail panel ----------

        void ShowCardDetail(CardDef def, bool afford)
        {
            detail.gameObject.SetActive(true);
            detailTitle.text = $"{def.Name}  <size=32><color=#b07a10>{Loc.T("Yağ", "Oil")}: {def.cost}</color></size>" +
                               (def.exhaust ? $"  <size=26><color=#a04040>{Loc.T("(tükenir)", "(exhaust)")}</color></size>" : "");
            string hint = !afford ? $"\n<color=#c03030><b>{Loc.T("Yeterli Yağ yok.", "Not enough Oil.")}</b></color>"
                : def.target == Target.None ? "" : $"\n<color=#2a70c0><b>{Loc.T("Parlayan bir kareye dokun.", "Tap a glowing tile.")}</b></color>";
            detailBody.text = def.Desc + hint;
            detailPlay.gameObject.SetActive(def.target == Target.None && afford);
            detailBody.rectTransform.offsetMax = new Vector2(def.target == Target.None ? -290 : -34, -82);
        }

        void ShowInfo(string title, string body)
        {
            detail.gameObject.SetActive(true);
            detailTitle.text = title;
            detailBody.text = body;
            detailPlay.gameObject.SetActive(false);
            detailBody.rectTransform.offsetMax = new Vector2(-34, -82);
        }

        void HideDetail() { if (detail) detail.gameObject.SetActive(false); }

        void ShowTileInfo(Hex h)
        {
            var t = board.Get(h);
            var p = fleet.At(h);
            Sfx.Play("Audio/UI/tick_002", 0.5f);
            if (p != null && t.revealed)
            {
                string st = p.firing ? Loc.T("\n<b>Bu tur limana ateş edecek!</b>", "\n<b>Will fire at the port this turn!</b>") : "";
                if (p.stunned > 0) st = Loc.T("\n<b>Sis içinde: bu tur hareket edemez.</b>", "\n<b>In smoke: can't move this turn.</b>");
                ShowInfo($"{p.Name}  <size=32><color=#c03030>{new string('♥', p.hp)}</color></size>", p.Info + st);
            }
            else if (p != null)
                ShowInfo(Loc.T("Sisteki gemi", "Ship in the fog"), Loc.T("Bayrağı görünen bir korsan. Türünü görmek için sisi aç.", "A pirate flag above the fog. Clear the fog to see what it is."));
            else if (!t.revealed)
                ShowInfo(Loc.T("Sis", "Fog"), Loc.T("Altında hazine, batık ya da pusu olabilir. Gözcü ile aç.", "Treasure, a wreck or an ambush may hide below. Use a Scout."));
            else if (t.structure == Structure.Ruin)
                ShowInfo(Loc.T("Kayıp Fener", "Lost Lighthouse"), Loc.T("Fener kartıyla yak. Hepsini yakınca kazanırsın. Yanan her kayıp fener her tur +1 Yağ verir.", "Relight it with a Lighthouse card. Light them all to win. Each one gives +1 Oil every turn."));
            else if (t.structure == Structure.RuinLit)
                ShowInfo(Loc.T("Yanan Kayıp Fener", "Relit Lighthouse"), Loc.T("Her tur +1 Yağ veriyor. Çevresi aydınlık: korsanlar giremez.", "Gives +1 Oil every turn. Its light keeps pirates out."));
            else if (t.structure == Structure.Port)
                ShowInfo(Loc.T($"Liman  {portHp}/{MaxHp} ♥", $"Port  {portHp}/{MaxHp} ♥"), Loc.T("Korsanların hedefi. Canı biterse kaybedersin. Rüzgar ve Onarım kartları buraya oynanır.", "The pirates' target. Lose all health and you lose. Wind and Repair are played here."));
            else if (t.structure == Structure.Lighthouse)
                ShowInfo(Loc.T("Fenerin", "Your Lighthouse"), Loc.T("Çevresi aydınlık: korsanlar giremez. 2 kare yakındaki gemiler Top menzilinde.", "Its light keeps pirates out. Ships within 2 tiles are in Cannon range."));
            else if (t.buoy > 0)
                ShowInfo(Loc.T("Şamandıra", "Buoy"), Loc.T($"Gemiler buradan geçemez. {t.buoy} tur kaldı.", $"Ships can't pass. {t.buoy} turns left."));
            else if (t.lit)
                ShowInfo(Loc.T("Aydınlık deniz", "Lit water"), Loc.T("Korsanlar ışığa giremez (hayaletler hariç).", "Pirates can't enter light (except ghosts)."));
            else HideDetail();
        }

        void ShowDeckInfo()
        {
            if (!board || !playing) return;
            string List(IEnumerable<CardType> l) => string.Join(", ", l.GroupBy(c => c).OrderBy(g => g.Key).Select(g => $"{g.Count()}× {Cards.Title(g.Key)}"));
            ShowInfo(Loc.T("Deste", "Deck"),
                Loc.T($"<b>Çekilecek ({drawPile.Count}):</b> {List(drawPile)}\n<b>Atık ({discard.Count}):</b> {List(discard)}\nÇekme destesi bitince atıklar karılıp geri gelir.",
                      $"<b>To draw ({drawPile.Count}):</b> {List(drawPile)}\n<b>Discard ({discard.Count}):</b> {List(discard)}\nWhen the deck runs out, the discard is reshuffled."));
        }

        void PulseOil() { if (oilBox) StartCoroutine(Tween.Scale(oilBox, Vector3.one * 1.25f, Vector3.one, 0.35f)); }

        // ---------- toast / banner / floating text ----------

        public void Toast(string msg)
        {
            if (AutoRunning) return;
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastRoutine(msg));
        }

        IEnumerator ToastRoutine(string msg)
        {
            toastText.text = msg;
            for (float e = 0; e < 0.2f; e += Time.deltaTime) { toastGroup.alpha = e / 0.2f; yield return null; }
            toastGroup.alpha = 1;
            yield return new WaitForSeconds(2.4f);
            for (float e = 0; e < 0.4f; e += Time.deltaTime) { toastGroup.alpha = 1 - e / 0.4f; yield return null; }
            toastGroup.alpha = 0;
        }

        IEnumerator Banner(string text, Color c)
        {
            var b = UIKit.Rect("Banner", hud, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -90), new Vector2(0, 90));
            UIKit.Img(b, null, new Color(0.05f, 0.1f, 0.2f, 0.75f));
            var l = UIKit.Label(b, text, 90, c, TextAnchor.MiddleCenter, true);
            UIKit.Outline(l, new Color(0, 0, 0, 0.5f), 5);
            var g = b.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            Sfx.Play("Audio/UI/maximize_003", 0.5f, 0f);
            for (float e = 0; e < 0.2f; e += Time.deltaTime) { g.alpha = e / 0.2f; l.transform.localScale = Vector3.one * (1.3f - 0.3f * e / 0.2f); yield return null; }
            g.alpha = 1; l.transform.localScale = Vector3.one;
            yield return new WaitForSeconds(0.5f);
            for (float e = 0; e < 0.25f; e += Time.deltaTime) { g.alpha = 1 - e / 0.25f; yield return null; }
            Destroy(b.gameObject);
        }

        /// A number/word that rises from a point in the world and fades.
        public void FloatText(Vector3 world, string text, Color c)
        {
            if (AutoRunning || !cam) return;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0) return;
            var crt = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(crt, sp, null, out var local);
            var rt = UIKit.Rect("Float", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(600, 90), local);
            var l = UIKit.Label(rt, text, 56, c, TextAnchor.MiddleCenter, true);
            UIKit.Outline(l, new Color(0, 0, 0, 0.6f), 4);
            new GameObject("FloatRunner").AddComponent<CoRunner>().Run(FloatRoutine(rt, l));
        }

        static IEnumerator FloatRoutine(RectTransform rt, Text l)
        {
            Vector2 p = rt.anchoredPosition;
            Color c = l.color;
            for (float e = 0; e < 1.1f && rt; e += Time.deltaTime)
            {
                float k = e / 1.1f;
                rt.anchoredPosition = p + Vector2.up * (140 * (1 - (1 - k) * (1 - k)));
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.5f, 1.15f, k / 0.15f) : 1f);
                l.color = new Color(c.r, c.g, c.b, k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f);
                yield return null;
            }
            if (rt) Destroy(rt.gameObject);
        }

        // ---------- overlays ----------

        void CloseOverlays()
        {
            if (!canvas) return;
            foreach (var n in new[] { "ChapterIntro", "Settings", "Draft", "Popup", "Achievements", "Banner" })
            {
                var t = canvas.transform.Find(n);
                if (t) Destroy(t.gameObject);
                var t2 = hud ? hud.Find(n) : null;
                if (t2) Destroy(t2.gameObject);
            }
            Tutorial.Clear();
        }

        // ---------- achievement banner ----------

        // runs on its own object so StopAllCoroutines() on level change cannot freeze it mid-screen
        void OnAchievement(Achievements.Def d) => new GameObject("AchRunner").AddComponent<CoRunner>().Run(AchievementBanner(d));

        IEnumerator AchievementBanner(Achievements.Def d)
        {
            var b = UIKit.Rect("AchBanner", canvas.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
            UIKit.Place(b, new Vector2(0.5f, 1), new Vector2(900, 170), new Vector2(0, 200));
            UIKit.Img(b, "UI/panel", new Color(1f, 0.92f, 0.6f, 0.97f));
            var l = UIKit.Label(b, $"<size=30>{Loc.T("BAŞARIM AÇILDI", "ACHIEVEMENT UNLOCKED")}</size>\n<b>★ {Achievements.Name(d)}</b>", 46, Ink, TextAnchor.MiddleCenter);
            l.supportRichText = true;
            Sfx.Play("Audio/UI/glass_004", 0.7f, 0f);
            Vector2 hidden = new(0, 200), shown = new(0, -40);
            for (float e = 0; e < 0.35f && b; e += Time.unscaledDeltaTime) { b.anchoredPosition = Vector2.Lerp(hidden, shown, e / 0.35f); yield return null; }
            if (b) b.anchoredPosition = shown;
            yield return new WaitForSecondsRealtime(2.4f);
            for (float e = 0; e < 0.35f && b; e += Time.unscaledDeltaTime) { b.anchoredPosition = Vector2.Lerp(shown, hidden, e / 0.35f); yield return null; }
            if (b) Destroy(b.gameObject);
        }

        // ---------- end screen ----------

        void BuildEnd()
        {
            endPanel = UIKit.Full("End", canvas.transform);
            UIKit.Img(endPanel, null, new Color(0.05f, 0.1f, 0.2f, 0.7f));
            var card = UIKit.Rect("Card", endPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(900, 1000), Vector2.zero);
            UIKit.Img(card, "UI/panel", Color.white);

            endTitle = UIKit.Label(card, "", 90, Ink, TextAnchor.UpperCenter, true);
            endTitle.rectTransform.offsetMax = new Vector2(0, -70);

            endStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var srt = UIKit.Rect("Star", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                UIKit.Place(srt, new Vector2(0.5f, 1), new Vector2(170, 170), new Vector2((i - 1) * 200, -330 + (i == 1 ? 30 : 0)));
                endStars[i] = srt.gameObject.AddComponent<Image>();
                endStars[i].preserveAspect = true;
            }

            endBody = UIKit.Label(card, "", 40, Ink, TextAnchor.MiddleCenter);
            UIKit.Place(endBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(780, 220), new Vector2(0, -10));

            endNext = UIKit.Button(card, Loc.T("Sonraki", "Next"), "UI/btn_yellow", () =>
            {
                if (level.endless) ShowDraft(); else StartLevel(Mathf.Min(level.number + 1, LevelDef.Count));
            }, 60);
            UIKit.Place((RectTransform)endNext.transform, new Vector2(0.5f, 0), new Vector2(600, 150), new Vector2(0, 330));
            // rewarded continue: only on defeat, once per level, only when an ad is loaded
            adContinue = UIKit.Button(card, Loc.T("▶ Reklam izle: +2 ♥ ile devam", "▶ Watch ad: continue with +2 ♥"), "UI/btn_yellow", () =>
            {
                adContinue.interactable = false;
                Ads.ShowRewarded(reward: () => continueGranted = true, done: () =>
                {
                    if (continueGranted) ContinueAfterAd();
                    else adContinue.interactable = true;
                });
            }, 42);
            UIKit.Place((RectTransform)adContinue.transform, new Vector2(0.5f, 0), new Vector2(700, 150), new Vector2(0, 330));
            var retry = UIKit.Button(card, Loc.T("Tekrar", "Retry"), "UI/btn_blue", () => { if (level.endless) StartEndless(); else StartLevel(level); }, 50);
            UIKit.Place((RectTransform)retry.transform, new Vector2(0.5f, 0), new Vector2(330, 130), new Vector2(-175, 150));
            var home = UIKit.Button(card, Loc.T("Menü", "Menu"), "UI/btn_green", ShowMenu, 50);
            UIKit.Place((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(330, 130), new Vector2(175, 150));
            endPanel.gameObject.SetActive(false);
        }

        IEnumerator ShowEnd(bool win, int stars, string reason)
        {
            yield return new WaitForSeconds(win ? 1.2f : 0.8f);
            hud.gameObject.SetActive(false);
            endPanel.gameObject.SetActive(true);
            endTitle.text = win ? Loc.T("Zafer!", "Victory!") : Loc.T("Yenilgi", "Defeat");
            endBody.text = win
                ? (level.endless ? Loc.T($"Dalga {endlessWave} temizlendi!\nRekor: {Progress.EndlessBest}", $"Wave {endlessWave} cleared!\nBest: {Progress.EndlessBest}")
                    : stars == 3 ? Loc.T("Kusursuz! Liman hiç hasar almadı.", "Flawless! The port took no damage.")
                    : Loc.T("Bütün kayıp fenerler yeniden parlıyor.\n3 yıldız için limanı hasarsız koru.", "All the lost lighthouses shine again.\nKeep the port undamaged for 3 stars."))
                : reason + (level.endless ? Loc.T($"\nUlaştığın dalga: {endlessWave}  (Rekor: {Progress.EndlessBest})", $"\nWave reached: {endlessWave}  (Best: {Progress.EndlessBest})")
                    : Loc.T("\nİpucu: Tehdit kırmızıyken sayaç bitmeden önlem al.", "\nTip: when Threat is red, act before the countdown ends."));
            endNext.gameObject.SetActive(win && (level.endless || (!level.daily && level.number < LevelDef.Count)));
            adContinue.gameObject.SetActive(!win && !continueUsed && Ads.RewardedReady);
            // a short grace period, so a tap still in flight from gameplay can't start an ad by accident
            adContinue.interactable = false;
            StartCoroutine(EnableAdButtonSoon());
            endNext.GetComponentInChildren<Text>().text = level.endless ? Loc.T("Sonraki Dalga", "Next Wave") : Loc.T("Sonraki", "Next");
            var full = Resources.Load<Sprite>("UI/star");
            var empty = Resources.Load<Sprite>("UI/star_empty");
            for (int i = 0; i < 3; i++)
            {
                endStars[i].sprite = i < stars ? full : empty;
                endStars[i].transform.localScale = Vector3.zero;
            }
            for (int i = 0; i < 3; i++)
            {
                StartCoroutine(Tween.Scale(endStars[i].transform, Vector3.zero, Vector3.one, 0.45f));
                if (i < stars) Sfx.Play("Audio/UI/glass_00" + (i + 2), 0.6f, 0f);
                yield return new WaitForSeconds(0.25f);
            }
        }

        IEnumerator EnableAdButtonSoon() { yield return new WaitForSeconds(1f); if (adContinue) adContinue.interactable = true; }

        // ---------- endless: pick a card for the run ----------

        void ShowDraft()
        {
            endPanel.gameObject.SetActive(false);
            var panel = UIKit.Full("Draft", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.92f));
            var title = UIKit.Label(panel, Loc.T("Desteye bir kart ekle", "Add a card to your deck"), 60, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter, true);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000, 120), new Vector2(0, 520));
            var sub = UIKit.Label(panel, Loc.T($"Destende {runDeck.Count} kart var. Seçtiğin kart sonraki dalgalarda seninle.", $"Your deck has {runDeck.Count} cards. Your pick stays for the rest of the run."), 34, Color.white, TextAnchor.MiddleCenter);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(950, 100), new Vector2(0, 420));

            var pool = new List<CardType> { CardType.Lighthouse, CardType.Scout, CardType.Cannon, CardType.Volley, CardType.Buoy, CardType.Smoke, CardType.Wind, CardType.Repair, CardType.Oil, CardType.Logbook };
            var picks = pool.OrderBy(_ => Random.value).Take(3).ToList();
            for (int i = 0; i < picks.Count; i++)
            {
                var c = picks[i];
                var def = Cards.Def(c);
                var b = UIKit.Button(panel, def.Name, "UI/panel", () =>
                {
                    runDeck.Add(c);
                    Destroy(panel.gameObject);
                    NextWave();
                }, 40);
                b.GetComponent<Image>().color = def.tint;
                var rt = (RectTransform)b.transform;
                UIKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(310, 470), new Vector2((i - 1) * 330, 60));
                var name = b.GetComponentInChildren<Text>();
                name.color = Ink; name.GetComponent<Shadow>().enabled = false; name.alignment = TextAnchor.UpperCenter;
                name.rectTransform.offsetMin = new Vector2(14, 0); name.rectTransform.offsetMax = new Vector2(-14, -110);
                var cost = UIKit.Label(b.transform, $"{Loc.T("Yağ", "Oil")}: {def.cost}", 32, new Color(0.55f, 0.35f, 0.05f), TextAnchor.UpperCenter, true);
                cost.rectTransform.offsetMax = new Vector2(0, -40);
                var d = UIKit.Label(b.transform, def.Desc, 25, Ink, TextAnchor.UpperCenter);
                d.rectTransform.offsetMin = new Vector2(18, 24); d.rectTransform.offsetMax = new Vector2(-18, -175);
                d.resizeTextForBestFit = true; d.resizeTextMinSize = 18; d.resizeTextMaxSize = 25; d.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var skip = UIKit.Button(panel, Loc.T("Ekleme, devam et", "Skip"), "UI/btn_blue", () => { Destroy(panel.gameObject); NextWave(); }, 40);
            UIKit.Place((RectTransform)skip.transform, new Vector2(0.5f, 0.5f), new Vector2(460, 120), new Vector2(0, -320));
        }
    }

    /// Runs one coroutine, then deletes itself.
    public class CoRunner : MonoBehaviour
    {
        public void Run(IEnumerator co) => StartCoroutine(Wrap(co));
        IEnumerator Wrap(IEnumerator co) { yield return co; Destroy(gameObject); }
    }
}
