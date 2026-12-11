using UnityEngine;

namespace Fener
{
    public enum CardType { Lighthouse, Scout, Cannon, Wind, Repair, Volley, Buoy, Smoke, Oil, Logbook }

    /// What a card must be dropped on.
    public enum Target { FogEdge, Land, Ship, OwnLight, Water, Port, None }

    /// All card data in one table: cost, target, texts. Rules live in CardRules, effects in GameManager.
    public class CardDef
    {
        public CardType type;
        public int cost;
        public bool exhaust;          // removed for the rest of the level after use
        public Target target;
        public string trName, enName, trShort, enShort, trDesc, enDesc;
        public Color tint;
        public string sprite;

        public string Name => Loc.T(trName, enName);
        public string Short => Loc.T(trShort, enShort);
        public string Desc => Loc.T(trDesc, enDesc);
    }

    public static class Cards
    {
        static readonly Color Yellow = new(1f, 0.8f, 0.3f), Blue = new(0.4f, 0.72f, 1f), Red = new(1f, 0.42f, 0.38f),
            Green = new(0.45f, 0.9f, 0.65f), Purple = new(0.75f, 0.6f, 1f), Grey = new(0.8f, 0.82f, 0.88f), Orange = new(1f, 0.6f, 0.25f);

        public static readonly CardDef[] All =
        {
            new() { type = CardType.Lighthouse, cost = 2, target = Target.Land, tint = Yellow, sprite = "UI/btn_yellow",
                trName = "Fener", enName = "Lighthouse", trShort = "Işık ve görüş", enShort = "Light & sight",
                trDesc = "Açık bir karaya kur. Etrafındaki 1 kareyi aydınlatır, 2 kareyi görür. Işıktaki gemiler batar, korsanlar ışığa giremez. Kayıp fenere kurarsan onu yakar.",
                enDesc = "Build on revealed land. Lights 1 tile around, reveals 2. Ships in light sink; pirates can't enter it. Build on a lost lighthouse to relight it." },
            new() { type = CardType.Scout, cost = 1, target = Target.FogEdge, tint = Blue, sprite = "UI/btn_blue",
                trName = "Gözcü", enName = "Scout", trShort = "Sisi aç", enShort = "Clear fog",
                trDesc = "Sisin kenarındaki bir kareye gönder: o kare ve çevresi açılır. Hazine, batık ve pusular ortaya çıkar.",
                enDesc = "Send to a tile at the fog's edge: it and its neighbours are revealed, with any treasure, wrecks or ambushes." },
            new() { type = CardType.Cannon, cost = 1, target = Target.Ship, tint = Red, sprite = "UI/btn_red",
                trName = "Top Atışı", enName = "Cannon", trShort = "1 hasar", enShort = "1 damage",
                trDesc = "Bir fenere ya da limana en fazla 2 kare uzaktaki gemiye 1 hasar ver.",
                enDesc = "Deal 1 damage to a ship within 2 tiles of a lighthouse or the port." },
            new() { type = CardType.Wind, cost = 1, target = Target.Port, tint = Green, sprite = "UI/btn_green",
                trName = "Rüzgar", enName = "Wind", trShort = "Hepsini it", enShort = "Push all",
                trDesc = "Limana dokun: bütün gemiler limandan 1 kare uzağa itilir.",
                enDesc = "Tap the port: every ship is pushed 1 tile away from it." },
            new() { type = CardType.Repair, cost = 2, exhaust = true, target = Target.Port, tint = Green, sprite = "UI/btn_green",
                trName = "Onarım", enName = "Repair", trShort = "+1 can", enShort = "+1 health",
                trDesc = "Limana dokun: liman 1 can kazanır. Kullanınca bu bölüm için tükenir.",
                enDesc = "Tap the port: it regains 1 health. Exhausted for this level after use." },
            new() { type = CardType.Volley, cost = 2, target = Target.OwnLight, tint = Orange, sprite = "UI/btn_red",
                trName = "Yaylım Ateşi", enName = "Volley", trShort = "Alan hasarı", enShort = "Area damage",
                trDesc = "Bir fenerine ya da limana dokun: 2 kare içindeki BÜTÜN gemilere 1 hasar.",
                enDesc = "Tap one of your lights or the port: 1 damage to EVERY ship within 2 tiles." },
            new() { type = CardType.Buoy, cost = 1, target = Target.Water, tint = Grey, sprite = "UI/btn_grey",
                trName = "Şamandıra", enName = "Buoy", trShort = "Yolu kes", enShort = "Block a lane",
                trDesc = "Açık, boş bir deniz karesine 3 tur sürecek bir engel koy. Gemiler etrafından dolanmak zorunda kalır.",
                enDesc = "Block an empty revealed sea tile for 3 turns. Ships must sail around it." },
            new() { type = CardType.Smoke, cost = 1, target = Target.Ship, tint = Purple, sprite = "UI/btn_blue",
                trName = "Sis Bombası", enName = "Smoke Bomb", trShort = "Durdur", enShort = "Stall",
                trDesc = "Görünen bir gemiyi seç: bir sonraki korsan turunda yerinden kıpırdayamaz.",
                enDesc = "Pick a visible ship: it cannot move during the next pirate turn." },
            new() { type = CardType.Oil, cost = 0, exhaust = true, target = Target.None, tint = Yellow, sprite = "UI/btn_yellow",
                trName = "Yağ Varili", enName = "Oil Barrel", trShort = "+2 Yağ", enShort = "+2 Oil",
                trDesc = "Hemen 2 Yağ kazan. Kullanınca bu bölüm için tükenir.",
                enDesc = "Gain 2 Oil now. Exhausted for this level after use." },
            new() { type = CardType.Logbook, cost = 0, exhaust = true, target = Target.None, tint = Blue, sprite = "UI/btn_blue",
                trName = "Seyir Defteri", enName = "Logbook", trShort = "2 kart çek", enShort = "Draw 2",
                trDesc = "Hemen 2 kart çek. Kullanınca bu bölüm için tükenir.",
                enDesc = "Draw 2 cards now. Exhausted for this level after use." },
        };

        public static CardDef Def(CardType c) => All[(int)c];
        public static string Title(CardType c) => Def(c).Name;
        public static Color Tint(CardType c) => Def(c).tint;
    }
}
