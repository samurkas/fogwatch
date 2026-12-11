using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    /// Settings panel (menu and in-game pause) and the "How to Play" pages.
    public partial class GameManager
    {
        void ShowSettings(bool inGame)
        {
            var old = canvas.transform.Find("Settings");
            if (old) Destroy(old.gameObject);
            var panel = UIKit.Full("Settings", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.85f));
            var card = UIKit.Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(880, inGame ? 1420 : 1150), Vector2.zero);
            UIKit.Img(card, "UI/panel", Color.white);

            var title = UIKit.Label(card, inGame ? Loc.T("Duraklatıldı", "Paused") : Loc.T("Ayarlar", "Settings"), 70, Ink, TextAnchor.UpperCenter, true);
            title.rectTransform.offsetMax = new Vector2(0, -40);

            float y = -190;
            const float step = 135;
            void Row(string label, System.Func<bool> get, System.Action<bool> set)
            {
                var l = UIKit.Label(card, label, 44, Ink, TextAnchor.MiddleLeft, true);
                UIKit.Place(l.rectTransform, new Vector2(0.5f, 1), new Vector2(720, 110), new Vector2(0, y));
                Button b = null;
                b = UIKit.Button(card, "", get() ? "UI/btn_green" : "UI/btn_red", () =>
                {
                    set(!get());
                    b.GetComponent<Image>().sprite = Resources.Load<Sprite>(get() ? "UI/btn_green" : "UI/btn_red");
                    b.GetComponentInChildren<Text>().text = get() ? Loc.T("Açık", "On") : Loc.T("Kapalı", "Off");
                }, 40);
                b.GetComponentInChildren<Text>().text = get() ? Loc.T("Açık", "On") : Loc.T("Kapalı", "Off");
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(240, 105), new Vector2(240, y));
                y -= step;
            }
            Button Wide(string label, string sprite, System.Action a)
            {
                var b = UIKit.Button(card, label, sprite, a, 42);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(720, 115), new Vector2(0, y));
                y -= step;
                return b;
            }

            Row(Loc.T("Ses efektleri", "Sound effects"), () => Sfx.SoundOn, v => Sfx.SoundOn = v);
            Row(Loc.T("Müzik", "Music"), () => Sfx.MusicOn, v => Sfx.MusicOn = v);
            Row(Loc.T("Titreşim", "Vibration"), () => Haptics.On, v => { Haptics.On = v; if (v) Haptics.Buzz(); });
            Row(Loc.T("Bildirimler", "Notifications"), () => Notifier.On, v => Notifier.On = v);

            Wide(Loc.T("Dil: Türkçe  →  English", "Language: English  →  Türkçe"), "UI/btn_blue", () => SetLanguage(!Loc.EN));
            Wide(Loc.T("Nasıl Oynanır?", "How to Play"), "UI/btn_blue", () => ShowHowToPlay(0));
            if (inGame)
            {
                Wide(Loc.T("Bölümü Yeniden Başlat", "Restart Level"), "UI/btn_red", () =>
                {
                    Destroy(panel.gameObject);
                    if (level.endless) StartEndless(); else StartLevel(level);
                });
                Wide(Loc.T("Ana Menü", "Main Menu"), "UI/btn_blue", () => { Destroy(panel.gameObject); ShowMenu(); });
            }
            else
            {
                Wide(Loc.T("Rehberi Baştan Göster", "Replay Tutorials"), "UI/btn_blue", () =>
                {
                    Tutorial.ResetAll();
                    Toast(Loc.T("Rehberler yeniden gösterilecek.", "Tutorials will show again."));
                    Sfx.Confirm();
                });
            }

            // size the card to its rows, so adding a setting can never push into the buttons below
            card.sizeDelta = new Vector2(880, -y + 250);
            var close = UIKit.Button(card, inGame ? Loc.T("Devam", "Resume") : Loc.T("Kapat", "Close"), "UI/btn_yellow", () => Destroy(panel.gameObject), 48);
            UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(460, 130), new Vector2(0, 100));
            var ver = UIKit.Label(card, "v" + Application.version, 24, new Color(0.5f, 0.55f, 0.65f), TextAnchor.LowerRight);
            ver.rectTransform.offsetMax = new Vector2(-30, 0); ver.rectTransform.offsetMin = new Vector2(0, 20);
        }

        // ---------- how to play: short illustrated-by-words pages ----------

        static string[] HowPagesTr =
        {
            "<b>Amaç</b>\n\nAdalar sisle kaplı. Sisin içinde <color=#2a70c0><b>mavi ışıklı kayıp fenerler</b></color> var.\n\nHepsini <b>Fener</b> kartıyla yakarsan bölümü kazanırsın.\n\nOrtadaki <b>liman</b> korsanların hedefi. Canı biterse kaybedersin.",
            "<b>Akış</b>\n\n<color=#b07a10><b>Yağ</b></color> zamanla dolar. Kartın üstündeki sarı sayı maliyetidir.\n\nBir kart oynayınca yerine hemen yenisi gelir; elin hiç boşalmaz.\n\nKorsanlar birkaç saniyede bir hareket eder. Sağ alttaki sayaç ne kadar kaldığını gösterir; beklemek istemezsen ona bas.\n\nYanan her kayıp fener <b>Yağı daha hızlı</b> doldurur!",
            "<b>Korsanlar</b>\n\nKırmızı ok, korsanın bir sonraki hamlesidir.\n\nÜstteki <color=#c03030><b>Tehdit</b></color> kutusu, korsanlar şimdi hareket ederse limanın ne kadar hasar alacağını söyler. Sıfırlamaya çalış!\n\nKorsanlar <b>ışığa giremez</b>. Fenerlerle yollarını kes, toplarla batır.\n\nBir gemiye dokunursan ne yaptığını görürsün.",
            "<b>İpuçları</b>\n\n• Sis altında hazine (Yağ + kart), batık (Top) ya da pusu olabilir.\n• Şamandıra ve Sis Bombası korsanı geciktirir.\n• Yaylım Ateşi kalabalık filoya karşı güçlüdür.\n• Deste kutusuna dokun: hangi kartların kaldığını gör.\n• İki parmakla yakınlaştır, sürükleyerek haritayı kaydır.",
        };

        static string[] HowPagesEn =
        {
            "<b>Goal</b>\n\nThe islands are covered in fog. Inside it are <color=#2a70c0><b>blue-glowing lost lighthouses</b></color>.\n\nRelight them all with <b>Lighthouse</b> cards to win.\n\nThe <b>port</b> in the middle is the pirates' target. If its health runs out, you lose.",
            "<b>The flow</b>\n\n<color=#b07a10><b>Oil</b></color> fills up over time. The yellow number on a card is its cost.\n\nPlay a card and a new one takes its place; your hand never runs dry.\n\nPirates move every few seconds. The counter at the bottom right shows when; tap it to skip the wait.\n\nEach relit lighthouse makes <b>Oil fill faster</b>!",
            "<b>Pirates</b>\n\nRed arrows show each pirate's next move.\n\nThe <color=#c03030><b>Threat</b></color> box shows how much damage the port takes if the pirates move now. Get it to zero!\n\nPirates <b>can't enter light</b>. Block their lanes with lighthouses and sink them with cannons.\n\nTap a ship to see what it does.",
            "<b>Tips</b>\n\n• Fog hides treasure (Oil + card), wrecks (Cannon) or ambushes.\n• Buoys and Smoke Bombs slow pirates down.\n• Volley is strong against crowded fleets.\n• Tap the Deck box to see which cards are left.\n• Pinch to zoom, drag to move the map.",
        };

        void ShowHowToPlay(int page)
        {
            var old = canvas.transform.Find("HowTo");
            if (old) Destroy(old.gameObject);
            var pages = Loc.EN ? HowPagesEn : HowPagesTr;
            page = Mathf.Clamp(page, 0, pages.Length - 1);

            var panel = UIKit.Full("HowTo", canvas.transform);
            UIKit.Img(panel, null, new Color(0.04f, 0.08f, 0.16f, 0.9f));
            var card = UIKit.Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(920, 1300), Vector2.zero);
            UIKit.Img(card, "UI/panel", Color.white);
            var t = UIKit.Label(card, pages[page], 42, Ink, TextAnchor.UpperLeft);
            t.supportRichText = true;
            t.rectTransform.offsetMin = new Vector2(60, 240); t.rectTransform.offsetMax = new Vector2(-60, -60);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 28; t.resizeTextMaxSize = 42; t.verticalOverflow = VerticalWrapMode.Truncate;

            var dots = UIKit.Label(card, $"{page + 1} / {pages.Length}", 34, new Color(0.45f, 0.5f, 0.6f), TextAnchor.LowerCenter, true);
            dots.rectTransform.offsetMin = new Vector2(0, 200);

            if (page > 0)
            {
                var prev = UIKit.Button(card, "<", "UI/sq_blue", () => ShowHowToPlay(page - 1), 54);
                UIKit.Place((RectTransform)prev.transform, new Vector2(0.5f, 0), new Vector2(140, 120), new Vector2(-320, 100));
            }
            bool last = page == pages.Length - 1;
            var next = UIKit.Button(card, last ? Loc.T("Tamam", "Done") : Loc.T("İleri", "Next"), last ? "UI/btn_green" : "UI/btn_yellow",
                () => { if (last) Destroy(panel.gameObject); else ShowHowToPlay(page + 1); }, 48);
            UIKit.Place((RectTransform)next.transform, new Vector2(0.5f, 0), new Vector2(400, 130), new Vector2(60, 100));
        }
    }
}
