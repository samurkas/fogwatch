using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    /// Thin static front door, so game code can just say Tutorial.OnCardPlayed(...).
    public static class Tutorial
    {
        public static IEnumerator LevelStart(GameManager g) => g.TutLevelStart();
        public static void OnTurnStart(GameManager g, bool first) { if (!GameManager.AutoRunning) g.TutTurnStart(first); }
        public static void OnCardSelected(GameManager g, CardType c) { if (!GameManager.AutoRunning) g.TutCardSelected(c); }
        public static void OnCardPlayed(GameManager g, CardType c) { if (!GameManager.AutoRunning) g.TutCardPlayed(c); }
        public static void OnEndTurn(GameManager g) { if (!GameManager.AutoRunning) g.TutEndTurn(); }
        public static bool AllowCard(CardType c) => GameManager.AutoRunning || GameManager.I.TutAllow(c);
        public static void Clear() { if (GameManager.I) GameManager.I.TutClear(); }

        public static bool Seen(string key) => PlayerPrefs.GetInt("tut_" + key, 0) == 1;
        public static void Mark(string key) { PlayerPrefs.SetInt("tut_" + key, 1); PlayerPrefs.Save(); }

        public static void ResetAll()
        {
            foreach (var k in new[] { "guide1", "pirates", "threat" }) PlayerPrefs.DeleteKey("tut_" + k);
            foreach (CardType c in System.Enum.GetValues(typeof(CardType))) PlayerPrefs.DeleteKey("tut_card" + c);
            foreach (PirateKind k in System.Enum.GetValues(typeof(PirateKind))) PlayerPrefs.DeleteKey("tut_ship" + k);
            PlayerPrefs.Save();
        }
    }

    public partial class GameManager
    {
        enum Guide { Off, PickScout, PlayScout, Explore, LightRuin }
        Guide guide;
        CardType? onlyCard;
        RectTransform hintBox, focusFrame;

        bool Guided => !level.daily && !level.endless && level.number == 1;

        // ---------------- hooks ----------------

        internal IEnumerator TutLevelStart()
        {
            guide = Guide.Off; onlyCard = null;
            if (Guided && !Tutorial.Seen("guide1"))
            {
                yield return Popup(Loc.T("Hoş geldin, Fener Bekçisi!", "Welcome, Lighthouse Keeper!"),
                    Loc.T("Adalar sisle kaplı. Sisin içinde <color=#2a70c0><b>mavi ışıklı kayıp fenerler</b></color> var.\n\nGörevin: onları bulup yeniden yakmak. Ortadaki <b>limanını</b> da korsanlardan koru.",
                          "The islands are lost in fog. Somewhere inside are <color=#2a70c0><b>blue-glowing lost lighthouses</b></color>.\n\nYour job: find them and light them again, and keep your <b>port</b> in the middle safe from pirates."));
                yield return Popup(Loc.T("Kartlar ve Yağ", "Cards and Oil"),
                    Loc.T("<color=#b07a10><b>Yağ</b></color> zamanla dolar. Kartın üstündeki sarı sayı, <b>kaç Yağ</b> harcadığıdır.\n\nBir kart oynayınca yerine hemen yenisi gelir.\n\nKorsanlar birkaç saniyede bir hareket eder: kırmızı oklara bak ve önlem al!",
                          "<color=#b07a10><b>Oil</b></color> fills up over time. The yellow number on a card is its <b>Oil cost</b>.\n\nPlay a card and a new one takes its place at once.\n\nPirates move every few seconds: watch the red arrows and react!"), OilBox);
                guide = Guide.PickScout;
                foreach (var c in new[] { CardType.Scout, CardType.Lighthouse }) Tutorial.Mark("card" + c);
                yield break;
            }

            // first pirates
            if (!level.daily && !level.endless && level.number == 2 && !Tutorial.Seen("pirates"))
            {
                Tutorial.Mark("pirates");
                yield return Popup(Loc.T("Korsan geliyor!", "Pirates!"),
                    Loc.T("<color=#c03030><b>Kırmızı ok</b></color>, korsanın bir sonraki hamlesini gösterir. Limana ulaşırsa can kaybedersin.\n\n<b>Top Atışı</b> ile batır (fenere ya da limana 2 kare yakınsa).\nKorsanlar <b>ışığa giremez</b>: fenerlerle yolunu kes.\n\nBir gemiye dokunarak ne yaptığını görebilirsin.",
                          "The <color=#c03030><b>red arrow</b></color> shows a pirate's next move. If it reaches the port, you lose health.\n\nSink it with a <b>Cannon</b> (within 2 tiles of a light or the port).\nPirates <b>can't enter light</b>: block their lanes with lighthouses.\n\nTap a ship to see what it does."), ThreatChip);
                Tutorial.Mark("card" + CardType.Cannon);
            }
            if (!level.daily && !level.endless && level.number == 3 && !Tutorial.Seen("threat"))
            {
                Tutorial.Mark("threat");
                yield return Popup(Loc.T("Tehdit ve takviye", "Threat and reinforcements"),
                    Loc.T("Soldaki <color=#c03030><b>Tehdit</b></color> kutusu: turu şimdi bitirirsen limanın alacağı hasar.\nSağdaki kutu: yeni korsanın kaç tur sonra geleceği.\n\nYanan her kayıp fener <b>her tur +1 Yağ</b> verir. Önce hangisini yakacağını iyi seç!",
                          "The <color=#c03030><b>Threat</b></color> box on the left: damage your port takes if you end the turn now.\nThe box on the right: turns until the next pirate arrives.\n\nEach relit lighthouse gives <b>+1 Oil every turn</b>. Choose which to light first!"), ThreatChip);
            }

            // new cards in this deck
            var deck = level.endless ? runDeck : level.deck;
            var fresh = deck.Distinct().Where(c => !Tutorial.Seen("card" + c)).ToList();
            if (fresh.Count > 0)
            {
                foreach (var c in fresh) Tutorial.Mark("card" + c);
                string body = string.Join("\n\n", fresh.Select(c => $"<b>{Cards.Def(c).Name}</b>  <color=#b07a10>({Loc.T("Yağ", "Oil")} {Cards.Def(c).cost})</color>\n{Cards.Def(c).Desc}"));
                yield return Popup(fresh.Count == 1 ? Loc.T("Yeni kart!", "New card!") : Loc.T("Yeni kartlar!", "New cards!"), body);
            }
        }

        internal void TutTurnStart(bool first)
        {
            // new ship types on the board
            var kinds = fleet.ships.Where(s => !s.dead && s.kind != PirateKind.Small).Select(s => s.kind).Distinct()
                .Where(k => !Tutorial.Seen("ship" + k)).ToList();
            if (kinds.Count > 0)
            {
                foreach (var k in kinds) Tutorial.Mark("ship" + k);
                var sample = fleet.ships.First(s => !s.dead && s.kind == kinds[0]);
                StartCoroutine(Popup(Loc.T("Yeni düşman: ", "New enemy: ") + sample.Name, sample.Info +
                    Loc.T("\n\nGemiye dokunarak bilgisini her zaman görebilirsin.", "\n\nTap any ship to see this again.")));
            }

            switch (guide)
            {
                case Guide.PickScout:
                    onlyCard = CardType.Scout;
                    Hint(Loc.T("<b>Gözcü</b> kartına dokun.", "Tap the <b>Scout</b> card."), CardRect(CardType.Scout));
                    break;
                case Guide.Explore:
                    Hint(Loc.T("Yeni tur: Yağ doldu, 5 yeni kart geldi. Mavi ışığa doğru sisi aç!", "New turn: Oil refilled, 5 new cards. Clear the fog toward the blue light!"), null);
                    break;
                case Guide.LightRuin:
                    LightRuinHint();
                    break;
            }
        }

        internal void TutCardSelected(CardType c)
        {
            if (guide == Guide.PickScout && c == CardType.Scout)
            {
                guide = Guide.PlayScout;
                Hint(Loc.T("Parlayan karelerden birine dokun: o bölgenin sisi açılır.", "Tap one of the glowing tiles: the fog there clears."), null);
            }
            if (guide == Guide.LightRuin && c == CardType.Lighthouse)
                Hint(Loc.T("Kayıp fenerin üstüne dokun!", "Tap the lost lighthouse!"), null);
        }

        internal void TutCardPlayed(CardType c)
        {
            if (guide == Guide.Off) return;
            if (guide == Guide.PlayScout) { guide = Guide.Explore; onlyCard = null; }
            bool ruinSeen = board.ruins.Any(r => board.Get(r).revealed && board.Get(r).structure == Structure.Ruin);
            if (ruinSeen) { guide = Guide.LightRuin; LightRuinHint(); return; }
            if (guide == Guide.Explore)
            {
                if (!hand.Any(CanPlayNow))
                    Hint(Loc.T("Yağın bitti. Sağdaki <b>Korsanlar</b> düğmesine bas: zaman ilerlesin, Yağ dolsun.", "Out of Oil. Press the <b>Pirates</b> button: time moves on and your Oil refills."), EndTurnButton);
                else
                    Hint(Loc.T("Harika! Sisin üstünde parlayan <color=#2a70c0><b>mavi ışığa</b></color> doğru açmaya devam et.", "Great! Keep clearing toward the <color=#2a70c0><b>blue light</b></color> above the fog."), null);
            }
        }

        void LightRuinHint()
        {
            var r = CardRect(CardType.Lighthouse);
            if (r != null && oil >= Cards.Def(CardType.Lighthouse).cost)
                Hint(Loc.T("Kayıp fener açıldı! <b>Fener</b> kartını seç ve onun üstüne dokun.", "The lost lighthouse is revealed! Pick a <b>Lighthouse</b> card and tap it."), r);
            else
                Hint(Loc.T("Kayıp fener açıldı! Fener kartın ya da Yağın yok: <b>Korsanlar</b> düğmesine bas ve bekle.", "The lost lighthouse is revealed! No Lighthouse card or Oil yet: press <b>Pirates</b> and wait."), EndTurnButton);
        }

        internal void TutEndTurn()
        {
            if (guide != Guide.Off) Hint(null, null);
        }

        internal bool TutAllow(CardType c)
        {
            if (onlyCard == null || c == onlyCard) return true;
            Toast(Loc.T("Önce gösterilen kartı dene.", "Try the highlighted card first."));
            return false;
        }

        internal void TutClear()
        {
            if (hintBox) Destroy(hintBox.gameObject);
            if (focusFrame) Destroy(focusFrame.gameObject);
            onlyCard = null;
            guide = Guide.Off;
        }

        /// Called from EndLevel on a win in the guided level.
        void TutLevelWon()
        {
            if (guide != Guide.Off) Tutorial.Mark("guide1");
            TutClear();
        }

        // ---------------- UI pieces ----------------

        // cards slide in when dealt: wait for them to land before copying their position
        IEnumerator FocusLater(RectTransform focus, RectTransform owner)
        {
            yield return new WaitForSeconds(0.5f);
            if (focus && owner && owner == hintBox) focusFrame = MakeFocus(focus);
        }

        /// Pulsing yellow glow BEHIND a UI element (a sibling drawn first), so the element stays readable.
        static RectTransform MakeFocus(RectTransform focus)
        {
            var f = UIKit.Rect("TutFocus", focus.parent, focus.anchorMin, focus.anchorMax, focus.offsetMin - new Vector2(16, 16), focus.offsetMax + new Vector2(16, 16));
            f.pivot = focus.pivot;
            if (focus.anchorMin == focus.anchorMax) { f.sizeDelta = focus.sizeDelta + new Vector2(32, 32); f.anchoredPosition = focus.anchoredPosition; }
            var img = UIKit.Img(f, "UI/panel", new Color(1f, 0.9f, 0.2f, 0.95f));
            img.raycastTarget = false;
            f.SetSiblingIndex(focus.GetSiblingIndex());
            f.gameObject.AddComponent<UIPulse>();
            return f;
        }

        /// Non-blocking speech bubble + pulsing frame around a UI element.
        void Hint(string text, RectTransform focus)
        {
            if (hintBox) Destroy(hintBox.gameObject);
            if (focusFrame) Destroy(focusFrame.gameObject);
            if (string.IsNullOrEmpty(text)) return;

            hintBox = UIKit.Rect("TutHint", hud, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -420), new Vector2(-40, -280));
            var img = UIKit.Img(hintBox, "UI/panel", new Color(1f, 0.93f, 0.65f, 0.97f));
            img.raycastTarget = false;
            var l = UIKit.Label(hintBox, text, 44, Ink, TextAnchor.MiddleCenter, true);
            l.supportRichText = true;
            l.rectTransform.offsetMin = new Vector2(30, 10); l.rectTransform.offsetMax = new Vector2(-30, -10);
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 26; l.resizeTextMaxSize = 44; l.verticalOverflow = VerticalWrapMode.Truncate;
            StartCoroutine(Tween.Scale(hintBox, Vector3.one * 0.85f, Vector3.one, 0.3f));
            Sfx.Play("Audio/UI/question_001", 0.45f, 0f);

            if (focus)
            {
                StartCoroutine(FocusLater(focus, hintBox));
            }
        }

        /// Modal card with a title, text and a "Continue" button. Yields until closed.
        IEnumerator Popup(string title, string body, RectTransform focus = null)
        {
            var panel = UIKit.Full("Popup", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.72f));
            var card = UIKit.Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(920, 1000), new Vector2(0, 60));
            UIKit.Img(card, "UI/panel", Color.white);
            var t = UIKit.Label(card, title, 60, Ink, TextAnchor.UpperCenter, true);
            t.rectTransform.offsetMin = new Vector2(40, 850); t.rectTransform.offsetMax = new Vector2(-40, -45);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 36; t.resizeTextMaxSize = 60; t.verticalOverflow = VerticalWrapMode.Truncate;
            var b = UIKit.Label(card, body, 38, Ink, TextAnchor.UpperLeft);
            b.supportRichText = true;
            b.rectTransform.offsetMin = new Vector2(60, 210); b.rectTransform.offsetMax = new Vector2(-60, -170);
            b.resizeTextForBestFit = true; b.resizeTextMinSize = 24; b.resizeTextMaxSize = 38; b.verticalOverflow = VerticalWrapMode.Truncate;
            bool done = false;
            var ok = UIKit.Button(card, Loc.T("Devam", "Continue"), "UI/btn_yellow", () => done = true, 52);
            UIKit.Place((RectTransform)ok.transform, new Vector2(0.5f, 0), new Vector2(480, 140), new Vector2(0, 110));

            RectTransform frame = null;
            if (focus)
            {
                frame = MakeFocus(focus);
            }
            var g = panel.gameObject.AddComponent<CanvasGroup>();
            for (float e = 0; e < 0.25f; e += Time.deltaTime) { g.alpha = e / 0.25f; card.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, e / 0.25f); yield return null; }
            g.alpha = 1; card.localScale = Vector3.one;
            Sfx.Play("Audio/UI/open_002", 0.5f, 0f);
            while (!done && panel) yield return null;
            if (frame) Destroy(frame.gameObject);
            if (panel) Destroy(panel.gameObject);
        }
    }

    /// Gentle size + alpha pulse for UI highlight frames.
    public class UIPulse : MonoBehaviour
    {
        Image img; float a;
        void Start() { img = GetComponent<Image>(); a = img ? img.color.a : 1; }
        void Update()
        {
            float k = (Mathf.Sin(Time.unscaledTime * 6f) + 1) * 0.5f;
            transform.localScale = Vector3.one * (1f + 0.04f * k);
            if (img) { var c = img.color; c.a = a * (0.5f + 0.5f * k); img.color = c; }
        }
    }
}
